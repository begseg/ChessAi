import { describe, expect, it } from "vitest";
import {
  appendClassroomChatEvent,
  classroomChatEventDescription,
  createClassroomChatEvent,
} from "./classroomChatEvents";

describe("classroom chat operational events", () => {
  it("orders events and ignores an already received realtime event", () => {
    const later = createClassroomChatEvent("session-1", "transmission-started", undefined, "2026-11-20T15:02:00Z", "transmission-1");
    const earlier = createClassroomChatEvent("session-1", "session-opened", undefined, "2026-11-20T15:01:00Z", "session-1-open");
    const events = appendClassroomChatEvent(appendClassroomChatEvent(appendClassroomChatEvent([], later), earlier), later);

    expect(events.map((event) => event.id)).toEqual(["session-1-open", "transmission-1"]);
  });

  it("collapses the immediate SignalR echo of an action initiated by the teacher", () => {
    const local = createClassroomChatEvent("session-1", "transmission-started", undefined, "2026-11-20T15:02:00.000Z", "local");
    const realtimeEcho = createClassroomChatEvent("session-1", "transmission-started", undefined, "2026-11-20T15:02:01.000Z", "signalr");

    expect(appendClassroomChatEvent(appendClassroomChatEvent([], local), realtimeEcho)).toEqual([local]);
  });

  it("describes hand and microphone events for the student and teacher", () => {
    const hand = createClassroomChatEvent("session-1", "hand-raised", "student-1", "2026-11-20T15:01:00Z", "hand-1");
    const invitation = createClassroomChatEvent("session-1", "microphone-invited", "student-1", "2026-11-20T15:02:00Z", "mic-1");

    expect(classroomChatEventDescription(hand, "student-1", "Ana")).toBe("Levantaste la mano.");
    expect(classroomChatEventDescription(hand, "teacher-1", "Ana")).toBe("Ana levantó la mano.");
    expect(classroomChatEventDescription(invitation, "student-1", "Ana")).toBe("El docente te invitó a activar el micrófono.");
    expect(classroomChatEventDescription(invitation, "teacher-1", "Ana")).toBe("Invitación de micrófono enviada a Ana.");
  });
});
