export type CourseActivityTool = "board" | "content";

export type CourseActivityTypeDefinition = {
  code: string;
  name: string;
  icon: string;
  tool: CourseActivityTool;
  help: string;
};

// Catálogo exacto de Chess_CURTipoActividad en legacy. Sólo "board" tiene
// herramienta propia; los demás tipos usan el visor/editor de hojas de legacy.
export const COURSE_ACTIVITY_TYPES: readonly CourseActivityTypeDefinition[] = [
  { code: "board", name: "Tablero", icon: "♞", tool: "board", help: "Abre el tablero interactivo de la sesión del aula." },
  { code: "video", name: "Video", icon: "▶", tool: "content", help: "Presenta el video y su material mediante hojas de contenido." },
  { code: "lesson", name: "Lección", icon: "▤", tool: "content", help: "Presenta la lección mediante hojas de contenido." },
  { code: "test", name: "Cuestionario", icon: "?", tool: "content", help: "Prepara el cuestionario mediante hojas de contenido." },
  { code: "resource", name: "Material", icon: "▣", tool: "content", help: "Publica el material mediante hojas de contenido." },
  { code: "homework", name: "Trabajo", icon: "✓", tool: "content", help: "Prepara el trabajo mediante hojas de contenido." },
  { code: "forum", name: "Foro", icon: "◉", tool: "content", help: "Prepara el foro mediante hojas de contenido." },
] as const;

export function getCourseActivityType(code: string | null | undefined): CourseActivityTypeDefinition {
  return COURSE_ACTIVITY_TYPES.find((item) => item.code === code?.trim().toLowerCase()) ?? COURSE_ACTIVITY_TYPES[0];
}
