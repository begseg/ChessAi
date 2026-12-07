import { AxiosError } from "axios";
import { afterEach, describe, expect, it, vi } from "vitest";
import { accessProblemFrom, apiClient, isRequestConflict, requestErrorDetail, requestProblemFrom, setAccessProblemHandler, setAccessToken, setSessionRefreshHandler, setUnauthorizedHandler } from "./apiClient";

const originalAdapter = apiClient.defaults.adapter;

afterEach(() => {
  apiClient.defaults.adapter = originalAdapter;
  setAccessToken(null);
  setUnauthorizedHandler(null);
  setSessionRefreshHandler(null);
  setAccessProblemHandler(null);
});

describe("accessProblemFrom", () => {
  it("translates safe authorization failures into actionable messages", () => {
    const academy = new AxiosError("Not found");
    academy.response = { status: 404, data: { code: "academy.not_found" } } as typeof academy.response;
    const teaching = new AxiosError("Not found");
    teaching.response = { status: 404, data: { code: "teaching.session_not_found" } } as typeof teaching.response;

    expect(accessProblemFrom(academy)).toMatchObject({ title: "Recurso no disponible" });
    expect(accessProblemFrom(teaching)).toMatchObject({ title: "Sesión docente no disponible" });
    expect(accessProblemFrom(new Error("network"))).toBeUndefined();
  });
});

describe("requestProblemFrom", () => {
  it("keeps authentication form errors local and turns transport/server faults into safe recovery copy", () => {
    const network = new AxiosError("Network", "ERR_NETWORK", { url: "/academias" } as never);
    const server = new AxiosError("Server");
    server.response = { status: 503, data: {} } as typeof server.response;
    const authForm = new AxiosError("Unauthorized", "ERR_BAD_REQUEST", { url: "/auth/login" } as never);

    expect(requestProblemFrom(network)).toMatchObject({ title: "No se pudo conectar" });
    expect(requestProblemFrom(server)).toMatchObject({ title: "Servicio no disponible" });
    expect(requestProblemFrom(authForm)).toBeUndefined();
  });
});

describe("isRequestConflict", () => {
  it("recognizes only HTTP 409 responses", () => {
    const conflict = new AxiosError("Conflict");
    conflict.response = { status: 409 } as typeof conflict.response;
    const forbidden = new AxiosError("Forbidden");
    forbidden.response = { status: 403 } as typeof forbidden.response;

    expect(isRequestConflict(conflict)).toBe(true);
    expect(isRequestConflict(forbidden)).toBe(false);
    expect(isRequestConflict(new Error("network"))).toBe(false);
  });
});

describe("requestErrorDetail", () => {
  it("returns safe domain and model-validation messages and ignores malformed or network errors", () => {
    const validationError = new AxiosError("Bad request");
    validationError.response = {
      status: 400,
      data: { detail: "El PGN del ejercicio debe tener al menos dos caracteres." },
    } as typeof validationError.response;

    const malformedError = new AxiosError("Bad request");
    malformedError.response = { status: 400, data: { detail: 42 } } as typeof malformedError.response;

    const academyError = new AxiosError("Bad request");
    academyError.response = { status: 400, data: { code: "academy.country_not_found" } } as typeof academyError.response;

    const battleRushError = new AxiosError("Bad request");
    battleRushError.response = { status: 400, data: { code: "battle_rush.insufficient_puzzles" } } as typeof battleRushError.response;

    const modelError = new AxiosError("Bad request");
    modelError.response = {
      status: 400,
      data: { code: "request.validation_failed", errors: { Name: ["El nombre es obligatorio."] } },
    } as typeof modelError.response;

    const forbidden = new AxiosError("Forbidden");
    forbidden.response = { status: 403, data: { code: "identity.access_denied" } } as typeof forbidden.response;

    expect(requestErrorDetail(validationError)).toBe("El PGN del ejercicio debe tener al menos dos caracteres.");
    expect(requestErrorDetail(academyError)).toBe("El país seleccionado ya no está activo. Elige otro país o deja el campo sin asignar.");
    expect(requestErrorDetail(battleRushError)).toContain("No quedan ejercicios nuevos");
    expect(requestErrorDetail(modelError)).toBe("El nombre es obligatorio.");
    expect(requestErrorDetail(forbidden)).toContain("no tiene permiso");
    expect(requestErrorDetail(malformedError)).toBeUndefined();
    expect(requestErrorDetail(new Error("network"))).toBeUndefined();
  });
});

describe("expired protected sessions", () => {
  it("renews the session and retries the protected request before expiring it", async () => {
    const handler = vi.fn();
    const refresh = vi.fn(async () => {
      setAccessToken("fresh-access-token");
      return "fresh-access-token";
    });
    setAccessToken("stale-access-token");
    setUnauthorizedHandler(handler);
    setSessionRefreshHandler(refresh);
    apiClient.defaults.adapter = async (config) => {
      if (config.headers.Authorization === "Bearer fresh-access-token") {
        return { data: { ok: true }, status: 200, statusText: "OK", headers: {}, config };
      }
      const response = { data: { detail: "La sesión fue revocada." }, status: 401, statusText: "Unauthorized", headers: {}, config };
      throw new AxiosError("Unauthorized", "ERR_BAD_REQUEST", config, undefined, response);
    };

    await expect(apiClient.get("/teaching/mine")).resolves.toMatchObject({ data: { ok: true } });
    expect(refresh).toHaveBeenCalledTimes(1);
    expect(handler).not.toHaveBeenCalled();
  });

  it("shares one renewal across concurrent protected requests", async () => {
    const refresh = vi.fn(async () => {
      await Promise.resolve();
      setAccessToken("fresh-access-token");
      return "fresh-access-token";
    });
    setAccessToken("stale-access-token");
    setSessionRefreshHandler(refresh);
    apiClient.defaults.adapter = async (config) => {
      if (config.headers.Authorization === "Bearer fresh-access-token") {
        return { data: { ok: true }, status: 200, statusText: "OK", headers: {}, config };
      }
      const response = { data: {}, status: 401, statusText: "Unauthorized", headers: {}, config };
      throw new AxiosError("Unauthorized", "ERR_BAD_REQUEST", config, undefined, response);
    };

    await expect(Promise.all([apiClient.get("/one"), apiClient.get("/two")])).resolves.toHaveLength(2);
    expect(refresh).toHaveBeenCalledTimes(1);
  });

  it("expires the mounted session only when renewal fails, and ignores authentication form errors", async () => {
    const handler = vi.fn();
    setAccessToken("stale-access-token");
    setUnauthorizedHandler(handler);
    setSessionRefreshHandler(vi.fn().mockRejectedValue(new Error("refresh failed")));
    apiClient.defaults.adapter = async (config) => {
      const response = { data: { detail: "La sesión fue revocada." }, status: 401, statusText: "Unauthorized", headers: {}, config };
      throw new AxiosError("Unauthorized", "ERR_BAD_REQUEST", config, undefined, response);
    };

    await expect(apiClient.get("/teaching/mine")).rejects.toThrow("Unauthorized");
    expect(handler).toHaveBeenCalledTimes(1);

    await expect(apiClient.post("/auth/login", { email: "x", password: "x" })).rejects.toThrow("Unauthorized");
    expect(handler).toHaveBeenCalledTimes(1);
  });
});
