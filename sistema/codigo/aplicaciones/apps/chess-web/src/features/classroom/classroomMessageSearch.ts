export type SearchableClassroomMessage = {
  body: string;
  senderName: string;
  sentAtUtc?: string;
  attachmentFileName?: string | null;
};

const normalizeSearchValue = (value: string) => value
  .normalize("NFD")
  .replace(/[\u0300-\u036f]/g, "")
  .toLocaleLowerCase();

export function filterClassroomMessages<T extends SearchableClassroomMessage>(messages: T[], query: string) {
  const normalized = normalizeSearchValue(query.trim());
  return normalized.length === 0
    ? messages
    : messages.filter((message) => normalizeSearchValue([
      message.senderName,
      message.body,
      message.attachmentFileName ?? "",
      message.sentAtUtc ?? "",
    ].join(" ")).includes(normalized));
}
