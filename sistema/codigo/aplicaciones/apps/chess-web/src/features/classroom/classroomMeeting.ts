export type ClassroomMeetingAvailability = {
  id: string;
  status: string;
  meetingUrl: string;
  transmissionActive?: boolean;
};

/** Returns only the deterministic, server-issued room for this durable classroom session. */
export function classroomMeetingUrl(
  session: ClassroomMeetingAvailability,
  allowInactive = false,
): string | undefined {
  if (session.status !== "Open" || !session.meetingUrl.trim() || (!allowInactive && session.transmissionActive === false)) return undefined;

  try {
    const url = new URL(session.meetingUrl);
    const sessionId = session.id.replaceAll("-", "").toLowerCase();
    const room = /^\/XT\.Lexon\.Session\.C_[0-9a-f]{32}_S_([0-9a-f]{32})$/i.exec(
      url.pathname,
    );
    if (
      url.protocol !== "https:" ||
      url.port ||
      url.username ||
      url.password ||
      url.search ||
      url.hash ||
      !url.hostname ||
      !room ||
      room[1].toLowerCase() !== sessionId
    )
      return undefined;
    return url.toString();
  } catch {
    return undefined;
  }
}

/** A provider room is usable only after the server has durably opened its classroom session. */
export function isOpenClassroomMeeting(session: ClassroomMeetingAvailability): boolean {
  return classroomMeetingUrl(session) !== undefined;
}
