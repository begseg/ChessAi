import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { ClassroomActivityRankingDialog } from "./ClassroomActivityRankingDialog";

describe("ClassroomActivityRankingDialog", () => {
  it("muestra exclusivamente la instantánea publicada y conserva el orden del servidor", () => {
    const onClose = vi.fn();
    render(<ClassroomActivityRankingDialog publication={{ publicationId: "p1", classroomSessionId: "s1", courseActivityId: "a1", activityName: "Evaluación final", activityType: "test", publishedAtUtc: "2026-11-21T10:00:00Z", results: [
      { studentUserId: "u1", studentName: "Ana", completedCount: 3, totalCount: 3, score: 18, maximumScore: 20, rank: 1, lastCompletedAtUtc: "2026-11-21T09:59:00Z" },
      { studentUserId: "u2", studentName: "Luis", completedCount: 2, totalCount: 3, score: 15, maximumScore: 20, rank: 2, lastCompletedAtUtc: "2026-11-21T10:00:00Z" },
    ] }} onClose={onClose} />);

    expect(screen.getByRole("heading", { name: "Resultados de Evaluación final" })).toBeTruthy();
    const rows = within(screen.getByRole("table")).getAllByRole("row");
    expect(rows[1]).toHaveTextContent("Ana3 / 318 / 201");
    expect(rows[2]).toHaveTextContent("Luis2 / 315 / 202");
    fireEvent.click(screen.getByRole("button", { name: "Cerrar resultados" }));
    expect(onClose).toHaveBeenCalledOnce();
  });
});
