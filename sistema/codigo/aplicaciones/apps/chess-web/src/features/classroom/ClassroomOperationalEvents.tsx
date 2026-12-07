import {
  classroomChatEventDescription,
  type ClassroomChatEvent,
  type ClassroomChatEventKind,
} from "./classroomChatEvents";
import "./ClassroomChatEvents.css";

const eventIcon: Record<ClassroomChatEventKind, string> = {
  "session-opened": "●",
  "session-closed": "■",
  "transmission-started": "◉",
  "transmission-ended": "◎",
  "hand-raised": "✋",
  "microphone-invited": "🎙",
  "microphone-revoked": "🎙",
};

type Props = {
  events: ClassroomChatEvent[];
  viewerUserId?: string;
  participantName?: (userId: string) => string | undefined;
};

export const ClassroomOperationalEvents = ({ events, viewerUserId, participantName }: Props) => {
  if (events.length === 0) return null;
  return (
    <ol className="classroom-chat-events" aria-label="Eventos del aula" aria-live="polite">
      {events.map((event) => (
        <li className={`classroom-chat-event classroom-chat-event-${event.kind}`} key={event.id}>
          <span className="classroom-chat-event-icon" aria-hidden="true">{eventIcon[event.kind]}</span>
          <span>{classroomChatEventDescription(event, viewerUserId, event.participantUserId ? participantName?.(event.participantUserId) : undefined)}</span>
          <time dateTime={event.occurredAtUtc}>{new Date(event.occurredAtUtc).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</time>
        </li>
      ))}
    </ol>
  );
};

