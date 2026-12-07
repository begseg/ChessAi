import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FeedbackProvider } from "../components/FeedbackDialog";
import { AdminContactsPage } from "./AdminContactsPage";

const { get, post } = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn() }));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, post, put: vi.fn() },
}));
const contact = {
  id: "contact-1",
  firstName: "Ana",
  lastName: "Pérez",
  mobilePhone: "999111222",
  email: "ana@example.test",
  isActive: true,
  isPreferred: true,
  createdAtUtc: "2026-11-10T00:00:00Z",
  updatedAtUtc: "2026-11-10T00:00:00Z",
};
describe("AdminContactsPage", () => {
  afterEach(() => vi.clearAllMocks());
  it("separa grilla, detalle y edición de contactos", async () => {
    get.mockImplementation((path: string) =>
      Promise.resolve({
        data: path === "/admin/contacts" ? [contact] : contact,
      }),
    );
    render(
      <FeedbackProvider>
        <AdminContactsPage />
      </FeedbackProvider>,
    );
    expect(await screen.findByText("Ana")).toBeTruthy();
    fireEvent.click(screen.getByText("Ana").closest("tr")!);
    expect(await screen.findByText("Situación")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Editar contacto" }));
    expect(
      await screen.findByRole("heading", { name: "Editar contacto" }),
    ).toBeTruthy();
  });
  it("crea un contacto con los campos legacy", async () => {
    get.mockResolvedValue({ data: [] });
    post.mockResolvedValue({ data: contact });
    render(
      <FeedbackProvider>
        <AdminContactsPage />
      </FeedbackProvider>,
    );
    await screen.findByText("Registro de contactos");
    fireEvent.click(screen.getByRole("button", { name: "Nuevo contacto" }));
    fireEvent.change(screen.getByLabelText("Nombre"), {
      target: { value: "Ana" },
    });
    fireEvent.change(screen.getByLabelText("Apellidos"), {
      target: { value: "Pérez" },
    });
    fireEvent.change(screen.getByLabelText("Celular"), {
      target: { value: "999111222" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Guardar contacto" }));
    expect(post).toHaveBeenCalledWith(
      "/admin/contacts",
      expect.objectContaining({
        firstName: "Ana",
        lastName: "Pérez",
        mobilePhone: "999111222",
        isActive: true,
      }),
    );
  });
});
