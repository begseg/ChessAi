import { describe, expect, it } from "vitest";
import { filterClassroomMessages } from "./classroomMessageSearch";

describe("filterClassroomMessages", () => {
  it("busca por autor o contenido sin alterar el historial", () => {
    const messages = [{ senderName: "Docente", body: "Revisen el ejercicio" }, { senderName: "Ana", body: "Entendido" }];
    expect(filterClassroomMessages(messages, "docente")).toEqual([messages[0]]);
    expect(filterClassroomMessages(messages, "ejercicio")).toEqual([messages[0]]);
    expect(filterClassroomMessages(messages, "")).toHaveLength(2);
  });

  it("busca sin depender de tildes y también considera adjunto y fecha", () => {
    const messages = [
      { senderName: "José", body: "Revisión", attachmentFileName: "posición-final.pdf", sentAtUtc: "2026-11-20T15:30:00Z" },
      { senderName: "Ana", body: "Listo", attachmentFileName: null, sentAtUtc: "2026-11-20T16:00:00Z" },
    ];

    expect(filterClassroomMessages(messages, "jose")).toEqual([messages[0]]);
    expect(filterClassroomMessages(messages, "posicion-final")).toEqual([messages[0]]);
    expect(filterClassroomMessages(messages, "15:30")).toEqual([messages[0]]);
    expect(messages).toHaveLength(2);
  });
});
