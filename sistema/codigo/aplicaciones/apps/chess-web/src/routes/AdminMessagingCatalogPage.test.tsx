import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FeedbackProvider } from "../components/FeedbackDialog";
import { AdminMessagingCatalogPage } from "./AdminMessagingCatalogPage";

const { get, post } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, post, put: vi.fn(), delete: vi.fn() },
}));
const announcement = {
  id: "a1",
  title: "Torneo abierto",
  shortDescription: "Inscripciones abiertas",
  description: "Participa.",
  startsAtUtc: "2026-11-10T00:00:00Z",
  endsAtUtc: "2026-11-12T00:00:00Z",
  status: "Active",
};

describe("AdminMessagingCatalogPage", () => {
  afterEach(() => vi.clearAllMocks());
  it("separa grilla, detalle y edición de anuncios", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data:
          path === "/admin/messages/announcements"
            ? [announcement]
            : announcement,
      }),
    );
    render(
      <FeedbackProvider>
        <AdminMessagingCatalogPage initialKind="announcements" />
      </FeedbackProvider>,
    );
    expect(await screen.findByText("Torneo abierto")).toBeTruthy();
    fireEvent.click(screen.getByText("Torneo abierto").closest("tr")!);
    expect(await screen.findByText("Descripción corta")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Editar anuncio" }));
    expect(
      await screen.findByRole("heading", { name: "Editar anuncio" }),
    ).toBeTruthy();
  });
  it("crea una transmisión con vínculo y estado", async () => {
    get.mockResolvedValue({ data: [] });
    post.mockResolvedValue({
      data: {
        ...announcement,
        linkUrl: "https://stream.example.test",
        shortDescription: undefined,
      },
    });
    render(
      <FeedbackProvider>
        <AdminMessagingCatalogPage initialKind="broadcasts" />
      </FeedbackProvider>,
    );
    await screen.findByText("Registro de transmisiones");
    fireEvent.click(screen.getByRole("button", { name: "Nueva transmisión" }));
    fireEvent.change(screen.getByLabelText("Título"), {
      target: { value: "Final en vivo" },
    });
    fireEvent.change(screen.getByLabelText("Vínculo"), {
      target: { value: "https://stream.example.test" },
    });
    fireEvent.click(
      screen.getByRole("button", { name: "Guardar transmisión" }),
    );
    expect(post).toHaveBeenCalledWith(
      "/admin/messages/broadcasts",
      expect.objectContaining({
        title: "Final en vivo",
        linkUrl: "https://stream.example.test",
        status: "Draft",
      }),
    );
  });
});
