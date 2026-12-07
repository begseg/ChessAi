const isSafeLocalPath = (value: string) =>
  value.startsWith("/") && !value.startsWith("//") && !value.includes("\\");

export function safeClassroomReturnPath(candidate: string | null | undefined, fallback: string) {
  return candidate && isSafeLocalPath(candidate) ? candidate : fallback;
}

export function classroomPathWithReturn(classroomPath: string, returnPath: string) {
  const safeReturn = safeClassroomReturnPath(returnPath, "/");
  const separator = classroomPath.includes("?") ? "&" : "?";
  return `${classroomPath}${separator}${new URLSearchParams({ returnUrl: safeReturn })}`;
}
