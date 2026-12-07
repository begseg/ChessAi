import { describe, expect, it } from "vitest";
import { classroomMeetingUrl, isOpenClassroomMeeting } from "./classroomMeeting";

const sessionId = "c91ae3f3-48e5-40f3-8d2d-482e655eb55e";
const issuedRoom = `https://jitsi.example.test/XT.Lexon.Session.C_8387ef37d63c4b8f9107aec68a72db76_S_${sessionId.replaceAll("-", "")}`;

describe("isOpenClassroomMeeting", () => {
  it("keeps scheduled and closed classrooms out of the provider even when the persisted room exists", () => {
    expect(isOpenClassroomMeeting({ id: sessionId, status: "Scheduled", meetingUrl: issuedRoom })).toBe(false);
    expect(isOpenClassroomMeeting({ id: sessionId, status: "Closed", meetingUrl: issuedRoom })).toBe(false);
  });

  it("requires the issued HTTPS room for the matching durable session", () => {
    expect(classroomMeetingUrl({ id: sessionId, status: "Open", meetingUrl: issuedRoom })).toBe(issuedRoom);
    expect(isOpenClassroomMeeting({ id: sessionId, status: "Open", meetingUrl: "javascript:alert(1)" })).toBe(false);
    expect(isOpenClassroomMeeting({ id: sessionId, status: "Open", meetingUrl: "" })).toBe(false);
    expect(isOpenClassroomMeeting({ id: sessionId, status: "Open", meetingUrl: `${issuedRoom}?unsafe=1` })).toBe(false);
    expect(isOpenClassroomMeeting({ id: sessionId, status: "Open", meetingUrl: issuedRoom.replace(sessionId.replaceAll("-", ""), "1e6e36218c4e45e8b1e3728cf1147b38") })).toBe(false);
  });

  it("keeps students out until the durable transmission is active while allowing the trainer preconnection", () => {
    const inactive = { id: sessionId, status: "Open", meetingUrl: issuedRoom, transmissionActive: false };
    expect(classroomMeetingUrl(inactive)).toBeUndefined();
    expect(classroomMeetingUrl(inactive, true)).toBe(issuedRoom);
    expect(classroomMeetingUrl({ ...inactive, transmissionActive: true })).toBe(issuedRoom);
  });
});
