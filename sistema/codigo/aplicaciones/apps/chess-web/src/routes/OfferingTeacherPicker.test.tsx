import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { OfferingTeacherPicker } from "./AdminAcademiesPage";

afterEach(cleanup);

describe("OfferingTeacherPicker", () => {
  const teachers = [
    { id: "teacher-1", displayName: "QA Docente", email: "qa-teacher@chess.local" },
    { id: "teacher-2", displayName: "Docente E2E", email: "docente-e2e@localhost" },
  ];

  it("shows readable teacher records, filters them and emits the selected id", () => {
    const onChange = vi.fn();
    render(<OfferingTeacherPicker teachers={teachers} value="" onChange={onChange} />);

    expect(screen.queryByText("QA Docente")).toBeNull();
    expect(screen.getByText(/Escribe una parte del nombre/)).toBeTruthy();

    fireEvent.change(screen.getByRole("searchbox", { name: "Buscar por nombre o correo" }), {
      target: { value: "qa-teacher" },
    });

    expect(screen.queryByText("Docente E2E")).toBeNull();
    fireEvent.click(screen.getByRole("option", { name: /QA Docente/ }));
    expect(onChange).toHaveBeenCalledWith("teacher-1");
    expect(screen.queryByRole("listbox")).toBeNull();
  });

  it("marks the current teacher as selected", () => {
    render(<OfferingTeacherPicker teachers={teachers} value="teacher-1" onChange={() => undefined} />);

    expect(screen.getByText("Docente seleccionado")).toBeTruthy();
    expect(screen.getByText("QA Docente")).toBeTruthy();
    expect(screen.getByText("qa-teacher@chess.local")).toBeTruthy();
    expect(screen.queryByRole("listbox")).toBeNull();
  });
});
