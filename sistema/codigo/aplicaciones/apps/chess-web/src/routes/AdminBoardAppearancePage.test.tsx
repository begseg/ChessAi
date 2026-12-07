import { fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import {
  AdminBordersPage,
  AdminCollectionsPage,
  AdminPiecesPage,
} from "./AdminBoardAppearancePage";

const { feedback, get } = vi.hoisted(() => ({
  feedback: { error: vi.fn(), success: vi.fn() },
  get: vi.fn(),
}));
vi.mock("../components/FeedbackDialog", () => ({
  useFeedback: () => feedback,
}));
vi.mock("../infrastructure/http/apiClient", () => ({
  apiClient: { get, post: vi.fn(), put: vi.fn() },
}));

afterEach(() => {
  feedback.error.mockReset();
  feedback.success.mockReset();
  get.mockReset();
});

describe("AdminBoardAppearancePage", () => {
  it("muestra primero la grilla uniforme de bordes y separa detalle y edición", async () => {
    get.mockResolvedValue({
      data: {
        boardThemes: [],
        pieceCollections: [],
        pieceVariants: [],
        pieceAssets: [],
        boardBorders: [
          {
            id: "border-1",
            code: "MOUNTAIN",
            name: "Montañas",
            imagePath: "/uploads/appearance/mountain.png",
            sortOrder: 1,
            status: "Active",
          },
        ],
      },
    });
    render(<AdminBordersPage />);

    expect(
      await screen.findByRole("heading", { name: "Registro de bordes" }),
    ).toBeTruthy();
    expect(screen.getByRole("columnheader", { name: "Imagen" })).toBeTruthy();
    expect(screen.getByAltText("Imagen de Montañas")).toHaveAttribute(
      "src",
      "/uploads/appearance/mountain.png",
    );
    expect(screen.queryByRole("heading", { name: "Nuevo borde" })).toBeNull();
    fireEvent.click(screen.getByText("Montañas").closest("tr")!);
    expect(await screen.findByLabelText("Detalle de borde")).toBeTruthy();
    expect(screen.getByText("Montañas")).toBeTruthy();
    expect(
      screen.queryByRole("heading", { name: "Registro de bordes" }),
    ).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Editar registro" }));
    expect(
      await screen.findByRole("heading", { name: "Editar borde" }),
    ).toBeTruthy();
    expect(screen.queryByLabelText("Detalle de borde")).toBeNull();
  });

  it("muestra Piezas como maestro canónico sin conteos ni registros hijos", async () => {
    get.mockResolvedValue({
      data: {
        boardThemes: [],
        pieceCollections: [
          {
            id: "collection-1",
            code: "CLASSIC",
            name: "Clásica",
            description: "",
            sortOrder: 1,
            status: "Active",
          },
        ],
        pieceVariants: [
          {
            id: "variant-1",
            pieceCollectionId: "collection-1",
            code: "WHITE",
            name: "Blancas",
            description: "",
            sortOrder: 1,
            status: "Active",
          },
        ],
        pieceAssets: [
          {
            id: "asset-1",
            pieceVariantId: "variant-1",
            color: "White",
            piece: "King",
            imagePath: "/uploads/appearance/king.png",
          },
        ],
        boardBorders: [],
      },
    });
    render(<AdminPiecesPage />);

    expect(
      await screen.findByRole("heading", { name: "Registro de piezas" }),
    ).toBeTruthy();
    expect(screen.getByText("Rey")).toBeTruthy();
    expect(screen.getAllByText("Activo protegido")).toHaveLength(6);
    expect(
      screen.queryByRole("columnheader", { name: "Configuración" }),
    ).toBeNull();
    expect(screen.queryByText("1 recurso visual")).toBeNull();
    fireEvent.click(screen.getByText("Rey").closest("tr")!);
    expect(screen.queryByText("Imágenes configuradas")).toBeNull();
    expect(
      screen.getByRole("heading", { name: "Registro de piezas" }),
    ).toBeTruthy();
  });

  it("navega colección → variante → pieza sin mezclar registros de otro padre", async () => {
    get.mockResolvedValue({
      data: {
        boardThemes: [],
        pieceCollections: [
          {
            id: "collection-1",
            code: "CLASSIC",
            name: "Clásica",
            description: "Colección base",
            sortOrder: 1,
            status: "Active",
          },
        ],
        pieceVariants: [
          {
            id: "variant-1",
            pieceCollectionId: "collection-1",
            code: "WHITE",
            name: "Blancas",
            description: "Variante clara",
            sortOrder: 1,
            status: "Active",
          },
        ],
        pieceAssets: [
          {
            id: "asset-1",
            pieceVariantId: "variant-1",
            color: "White",
            piece: "King",
            imagePath: "/uploads/appearance/king.png",
          },
        ],
        boardBorders: [],
      },
    });
    render(<AdminCollectionsPage />);

    expect(
      await screen.findByRole("heading", { name: "Registro de colecciones" }),
    ).toBeTruthy();
    fireEvent.click(screen.getByText("Clásica").closest("tr")!);
    expect(await screen.findByText("Variantes de piezas")).toBeTruthy();
    expect(screen.getAllByText("Blancas").length).toBeGreaterThan(0);
    fireEvent.click(
      screen
        .getAllByText("Blancas")
        .find((element) => element.closest("tr"))!
        .closest("tr")!,
    );
    expect(await screen.findByLabelText("Detalle de variante")).toBeTruthy();
    expect(screen.getByText("Imágenes de piezas")).toBeTruthy();
    expect(screen.getByText("Rey · Blancas")).toBeTruthy();
  });

  it("muestra una sola pieza base por colección aunque existan varias variantes y colores", async () => {
    get.mockResolvedValue({
      data: {
        boardThemes: [],
        pieceCollections: [
          {
            id: "collection-1",
            code: "GOLD",
            name: "Oro",
            description: "",
            sortOrder: 1,
            status: "Active",
          },
        ],
        pieceVariants: [
          {
            id: "variant-white",
            pieceCollectionId: "collection-1",
            code: "WHITE",
            name: "Blanco",
            description: "",
            sortOrder: 1,
            status: "Active",
          },
          {
            id: "variant-pink",
            pieceCollectionId: "collection-1",
            code: "PINK",
            name: "Rosa",
            description: "",
            sortOrder: 2,
            status: "Active",
          },
        ],
        pieceAssets: [
          {
            id: "bishop-white-player",
            pieceVariantId: "variant-white",
            color: "White",
            piece: "Bishop",
            imagePath: "/pieces/bishop.png",
          },
          {
            id: "bishop-black-player",
            pieceVariantId: "variant-white",
            color: "Black",
            piece: "Bishop",
            imagePath: "/pieces/bishop.png",
          },
          {
            id: "bishop-pink",
            pieceVariantId: "variant-pink",
            color: "White",
            piece: "Bishop",
            imagePath: "/pieces/bishop.png",
          },
          {
            id: "king-white-player",
            pieceVariantId: "variant-white",
            color: "White",
            piece: "King",
            imagePath: "/pieces/king.png",
          },
        ],
        boardBorders: [],
      },
    });

    render(<AdminCollectionsPage />);
    fireEvent.click((await screen.findByText("Oro")).closest("tr")!);

    expect(await screen.findByText(/2 piezas propias de la colección/)).toBeTruthy();
    expect(screen.getAllByText("Alfil")).toHaveLength(1);
    expect(screen.getAllByText("Rey")).toHaveLength(1);
    expect(screen.queryByRole("columnheader", { name: "Color" })).toBeNull();
    expect(screen.queryByRole("columnheader", { name: "Variante" })).toBeNull();
  });
});
