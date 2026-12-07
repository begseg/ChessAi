import { apiClient } from "../../infrastructure/http/apiClient";

export type ClassroomChatAttachment = { attachmentKey: string; attachmentFileName: string; attachmentContentType: string };
export type UploadedClassroomChatAttachment = { key: string; fileName: string; contentType: string };

export async function uploadClassroomChatAttachment(sessionId: string, file: File) {
  const form = new FormData();
  form.append("file", file);
  return (await apiClient.post<UploadedClassroomChatAttachment>(`/classroom-sessions/${sessionId}/chat-attachments`, form, { headers: { "Content-Type": "multipart/form-data" } })).data;
}

export async function downloadClassroomChatAttachment(sessionId: string, attachment: ClassroomChatAttachment) {
  const response = await apiClient.get<Blob>(`/classroom-sessions/${sessionId}/chat-attachments`, { params: { key: attachment.attachmentKey, fileName: attachment.attachmentFileName }, responseType: "blob" });
  const url = URL.createObjectURL(response.data);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = attachment.attachmentFileName;
  anchor.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 0);
}
