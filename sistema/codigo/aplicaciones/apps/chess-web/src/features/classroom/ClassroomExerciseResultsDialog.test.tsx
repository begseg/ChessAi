import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { ClassroomExerciseResultsDialog } from "./ClassroomExerciseResultsDialog";

describe("ClassroomExerciseResultsDialog", () => {
  it("muestra las cuatro columnas y conserva el orden publicado por el servidor", () => {
    const onClose = vi.fn();
    render(<ClassroomExerciseResultsDialog publication={{ publicationId: "p1", classroomSessionId: "s1", publishedAtUtc: "2026-11-21T10:00:00Z", results: [
      { studentUserId: "u1", studentName: "Ana", exerciseCount: 2, score: 180, rank: 1, lastFinishedAtUtc: "2026-11-21T09:59:00Z" },
      { studentUserId: "u2", studentName: "Luis", exerciseCount: 2, score: 120, rank: 2, lastFinishedAtUtc: "2026-11-21T10:00:00Z" },
    ] }} onClose={onClose} />);

    const table = screen.getByRole("table");
    expect(within(table).getByText("Alumno")).toBeTruthy();
    expect(within(table).getByText("Núm. ejercicio")).toBeTruthy();
    expect(within(table).getByText("Puntaje")).toBeTruthy();
    expect(within(table).getByText("Puesto")).toBeTruthy();
    expect(within(table).getAllByRole("row")[1]).toHaveTextContent("Ana21801");
    fireEvent.click(screen.getByRole("button", { name: "Cerrar resultados" }));
    expect(onClose).toHaveBeenCalledOnce();
  });

  it("muestra el estado vacío exacto de legacy", () => {
    render(<ClassroomExerciseResultsDialog publication={{ publicationId: "p1", classroomSessionId: "s1", publishedAtUtc: "2026-11-21T10:00:00Z", results: [] }} onClose={() => undefined} />);
    expect(screen.getByText("No hay alumnos registrados en la asistencia de esta sesión.")).toBeTruthy();
  });
});
