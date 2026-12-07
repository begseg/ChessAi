export type ClassroomLoadFailure = "denied" | "unavailable";

export function classroomLoadFailure(error: unknown): ClassroomLoadFailure {
  if (!error || typeof error !== "object" || !("response" in error)) return "unavailable";
  const response = error.response;
  if (!response || typeof response !== "object" || !("status" in response)) return "unavailable";
  return response.status === 401 || response.status === 403 ? "denied" : "unavailable";
}
