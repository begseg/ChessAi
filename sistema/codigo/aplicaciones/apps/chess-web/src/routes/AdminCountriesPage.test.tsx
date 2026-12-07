import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FeedbackProvider } from "../components/FeedbackDialog";
import { AdminCountriesPage } from "./AdminCountriesPage";

const { get, post } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, post, put: vi.fn(), delete: vi.fn() },
}));

const peru = {
  id: "country-1",
  code: "000001",
  name: "Perú",
  flagImagePath: null,
  isActive: true,
  academyUsageCount: 2,
};

describe("AdminCountriesPage", () => {
  afterEach(() => vi.clearAllMocks());

  it("separa grilla, detalle y edición del catálogo de países", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({ data: path === "/admin/countries" ? [peru] : peru }),
    );
    render(
      <FeedbackProvider>
        <AdminCountriesPage />
      </FeedbackProvider>,
    );
    expect(await screen.findByText("Perú")).toBeTruthy();
    fireEvent.click(screen.getByText("Perú").closest("tr")!);
    expect(await screen.findByText("Academias relacionadas")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Editar país" }));
    expect(
      await screen.findByRole("heading", { name: "Editar país" }),
    ).toBeTruthy();
  });

  it("crea un país local desde un formulario separado", async () => {
    get.mockResolvedValue({ data: [] });
    post.mockResolvedValue({ data: peru });
    render(
      <FeedbackProvider>
        <AdminCountriesPage />
      </FeedbackProvider>,
    );
    await screen.findByText("Registro de países");
    fireEvent.click(screen.getByRole("button", { name: "Nuevo país" }));
    fireEvent.change(screen.getByLabelText("Código"), {
      target: { value: "000001" },
    });
    fireEvent.change(screen.getByLabelText("Nombre"), {
      target: { value: "Perú" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar país" }));
    expect(post).toHaveBeenCalledWith("/admin/countries", {
      code: "000001",
      name: "Perú",
      isActive: true,
    });
  });
});
