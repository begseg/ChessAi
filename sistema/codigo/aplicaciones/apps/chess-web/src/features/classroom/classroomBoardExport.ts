export type ExportableBoard = { classroomSessionId: string; fen: string; revision: number };
export type ExportableAnnotations = { revision: number; annotations: unknown[] };

export function classroomBoardExportData(board: ExportableBoard, annotations?: ExportableAnnotations) {
  return JSON.stringify({
    format: "ChessFaceClassroomBoard/v1",
    exportedAtUtc: new Date().toISOString(),
    classroomSessionId: board.classroomSessionId,
    fen: board.fen,
    boardRevision: board.revision,
    annotationRevision: annotations?.revision ?? 0,
    annotations: annotations?.annotations ?? [],
  }, null, 2);
}

export function downloadClassroomBoardExport(board: ExportableBoard, annotations?: ExportableAnnotations) {
  const blob = new Blob([classroomBoardExportData(board, annotations)], { type: "application/json" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = `chessface-aula-${board.classroomSessionId}-r${board.revision}.json`;
  anchor.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 0);
}
