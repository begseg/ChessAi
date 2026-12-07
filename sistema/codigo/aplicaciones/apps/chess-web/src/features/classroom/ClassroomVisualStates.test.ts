import { describe, expect, it } from "vitest";
import { expectCssFragment } from "../../test/cssContract";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";

const appCss = readFileSync(resolve(process.cwd(), "src/index.css"), "utf8");
const teacherCss = readFileSync(resolve(process.cwd(), "src/routes/TeacherPage.css"), "utf8");
const teacherPage = readFileSync(resolve(process.cwd(), "src/routes/TeacherPage.tsx"), "utf8");
const academyPage = readFileSync(resolve(process.cwd(), "src/routes/AcademyPage.tsx"), "utf8");
const feedbackDialog = readFileSync(resolve(process.cwd(), "src/components/FeedbackDialog.tsx"), "utf8");
const classroomBoard = readFileSync(resolve(process.cwd(), "src/features/chess/ClassroomChessBoard.tsx"), "utf8");
const resultsCss = readFileSync(resolve(process.cwd(), "src/features/classroom/ClassroomExerciseResultsDialog.css"), "utf8");
const legacyParityCss = readFileSync(resolve(process.cwd(), "src/routes/ClassroomLegacyParity.css"), "utf8");

describe("AV-VIS-04 classroom visual states", () => {
  it("keeps the legacy selected and disabled toolbar states", () => {
    expect(teacherCss).toContain(".teacher-classroom-tool-tab.is-active");
    expect(teacherCss).toMatch(/teacher-classroom-tool-button:disabled\s*\{[^}]*color:\s*#b1b1b1;[^}]*opacity:\s*1;[^}]*pointer-events:\s*none;/s);
    expect(appCss).toContain(".academy-classroom-tool-tabs button.is-active");
    expect(appCss).toMatch(/academy-classroom-tool-group button:disabled\s*\{[^}]*color:\s*#b1b1b1;[^}]*opacity:\s*1;[^}]*cursor:\s*default;[^}]*pointer-events:\s*none;/s);
  });

  it("reveals contextual actions only on hover or keyboard focus", () => {
    expect(teacherCss).toMatch(/teacher-classroom-sidebar \.teacher-node-actions\s*\{[^}]*opacity:\s*0;[^}]*visibility:\s*hidden;[^}]*pointer-events:\s*none;/s);
    expect(teacherCss).toContain(".teacher-classroom-sidebar .teacher-course-content summary:hover > .teacher-node-actions");
    expect(teacherCss).toContain(".classroom-chat-message:focus-within .classroom-chat-board-roles");
  });

  it("reproduces legacy hover and selected states in the live PGN", () => {
    expect(appCss).toContain(".classroom-live-pgn-moves li button:hover");
    expect(appCss).toMatch(/classroom-live-pgn-moves li button\.is-current\s*\{[^}]*background:\s*#d8a63b;[^}]*color:\s*#111;[^}]*font-weight:\s*700;/s);
    expectCssFragment(appCss, ".classroom-live-pgn-panel > .classroom-pgn-navigation button:hover:not(:disabled)");
  });

  it("distinguishes received and own chat messages like legacy", () => {
    expect(appCss).toMatch(/classroom-chat-message\.is-own\s*\{[^}]*margin-left:\s*1\.9rem;[^}]*background:\s*#c7d3de;/s);
    expect(appCss).toMatch(/classroom-chat-message\s*\{[^}]*width:\s*85%;[^}]*background:\s*#fff;[^}]*box-shadow:\s*2px 2px 6px/s);
  });
});

describe("AV-VIS-05 classroom responsive parity", () => {
  it("uses one final LMSCourse parity sheet for both classroom roles", () => {
    expect(teacherPage).toContain('import "./ClassroomLegacyParity.css"');
    expect(academyPage).toContain('import "./ClassroomLegacyParity.css"');
    expect(legacyParityCss).toContain("--lms-header-height: 50px");
    expect(legacyParityCss).toContain("--lms-side-width: 210px");
    expect(legacyParityCss).toContain("--lms-live-width: 310px");
    expect(legacyParityCss).toContain("--lms-toolbar-height: 92px");
    expect(legacyParityCss).toContain(".teacher-classroom-page .teacher-classroom-shell");
    expect(legacyParityCss).toContain(".academy-classroom-page .academy-classroom-shell");
    expect(legacyParityCss).toMatch(/teacher-classroom-page \.teacher-classroom-workspace,[\s\S]*position: absolute !important;[\s\S]*inset: 0 !important;[\s\S]*display: block !important;[\s\S]*width: auto !important;/);
  });

  it("copies the full legacy back action and state-driven trainer tabs", () => {
    expect(teacherPage).toContain('className="teacher-classroom-back-icon"');
    expect(academyPage).toContain('className="academy-classroom-back-icon"');
    expect(legacyParityCss).toContain('.teacher-classroom-course-header > .teacher-classroom-back > span');
    expect(legacyParityCss).toMatch(/teacher-classroom-course-header > \.teacher-classroom-back,[\s\S]*flex: 0 0 auto !important;[\s\S]*flex-flow: row nowrap !important;[\s\S]*gap: 6\.5px;[\s\S]*margin-right: 10px;/);
    expect(legacyParityCss).toContain('.academy-classroom-course-header > .academy-classroom-back > span { display: inline !important; white-space: nowrap; }');
    expect(teacherPage).toContain('session.status === "Open" || tab !== "presentation"');
    expect(teacherPage).not.toContain('["interaction", "Interacción"]');
    expect(academyPage).not.toContain('>Presentación</button>');
    expect(academyPage).not.toContain('>Tablero</button>');
    expect(academyPage).not.toContain('>Asignación</button>');
    expect(teacherPage).toContain('<span>Pant. Completa</span>');
    expect(teacherPage).toContain('<span>Cargar PGN</span>');
    expect(teacherPage).toContain('<span>FEN</span>');
    expect(teacherPage).toContain('<span>Análisis</span>');
    expect(academyPage).toContain('<span>Solicitar</span>');
    expect(academyPage).toContain('<span>Girar</span>');
  });

  it("sizes the shared board from the real classroom region instead of viewport approximation", () => {
    expect(appCss).toMatch(/classroom-live-composition > div:first-child[\s\S]*grid-template-columns: minmax\(0, 1fr\);[\s\S]*grid-template-rows: auto minmax\(0, 1fr\) auto;/);
    expect(classroomBoard).toContain('className="classroom-board-stage-slot"');
    expect(appCss).toMatch(/classroom-live-composition\s+\.classroom-board-stage-slot[\s\S]*?container-type:\s*size;[\s\S]*?place-items:\s*center;/);
    expect(appCss).toMatch(/classroom-live-composition\s+\.shared-chess-board-frame[\s\S]*width:\s*100cqmin;[\s\S]*height:\s*100cqmin;[\s\S]*max-height:\s*100%;/);
    expect(appCss).toMatch(/classroom-live-composition\s+\.practice-board[\s\S]*height:\s*100%;/);
    expect(legacyParityCss).toMatch(/classroom-live-composition > div:first-child[\s\S]*width: 100% !important;[\s\S]*height: 100%;[\s\S]*grid-template-columns: minmax\(0,1fr\);[\s\S]*grid-template-rows: auto minmax\(0,1fr\) auto;/);
    expect(legacyParityCss).toMatch(/classroom-board-stage-slot[\s\S]*container-type: size;[\s\S]*place-items: center;/);
    expect(legacyParityCss).not.toContain('calc(100dvh - 152px)');
  });

  it("integrates the compact contextual actions with the ChessAI control palette", () => {
    expect(legacyParityCss).toMatch(/teacher-classroom-sidebar \.teacher-course-content summary \{[\s\S]*position: relative;[\s\S]*box-sizing: border-box;/);
    expect(legacyParityCss).toMatch(/teacher-classroom-sidebar \.teacher-node-actions \{[\s\S]*top: 50%;[\s\S]*right: 3px;[\s\S]*height: 18px;[\s\S]*align-items: center;[\s\S]*transform: translateY\(-50%\);/);
    expect(legacyParityCss).toMatch(/teacher-classroom-sidebar \.teacher-node-actions \.button \{[\s\S]*box-sizing: border-box;[\s\S]*flex: 0 0 18px;[\s\S]*width: 18px !important;[\s\S]*height: 18px !important;[\s\S]*display: inline-grid;[\s\S]*place-items: center;[\s\S]*padding: 0 !important;[\s\S]*border-radius: 4px;[\s\S]*background: linear-gradient\(180deg,#32c96d,#188d47\) !important;[\s\S]*color: #fff !important;/);
    expect(legacyParityCss).toMatch(/teacher-classroom-sidebar \.teacher-node-actions \.teacher-node-add \{[\s\S]*background: linear-gradient\(180deg,#32c96d,#188d47\) !important;/);
    expect(legacyParityCss).toMatch(/teacher-classroom-sidebar \.teacher-node-actions \.button\.is-danger \{[\s\S]*background: #b84a50 !important;/);
  });

  it("keeps the narrow live chat vertically distributed like LMSCourse", () => {
    expect(teacherPage).toContain('className="classroom-chat-filter"');
    expect(teacherPage).toContain('className="classroom-chat-feed"');
    expect(academyPage).toContain('className="classroom-chat-filter"');
    expect(academyPage).toContain('className="classroom-chat-feed"');
    expect(appCss).toMatch(/classroom-chat > \.inline-form[\s\S]*grid-template-areas: "message message" "attachment send";/);
    expect(appCss).toMatch(/classroom-chat > \.inline-form textarea[\s\S]*min-height: 70px;[\s\S]*max-height: 70px;/);
  });

  it("opens the selected authoring hierarchy and keeps the legacy add action at the end", () => {
    expect(teacherPage).toContain('<details className="teacher-content-module" open={classroomOnly || undefined}');
    expect(teacherPage).toContain('<details open={classroomOnly || undefined} key={category.id} className="teacher-content-category"');
    expect(teacherPage).toContain('className="teacher-classroom-add-module"');
    expect(legacyParityCss).toContain(".teacher-classroom-sidebar .teacher-content-category > summary");
    expect(legacyParityCss).toContain("background: #082427 !important");
    expect(legacyParityCss).toMatch(/teacher-content-module > \.teacher-content-category \{[\s\S]*margin-left: 14px;[\s\S]*padding-left: 10px;/);
    expect(legacyParityCss).toMatch(/teacher-content-category > \.teacher-content-activity::after \{[\s\S]*left: -16px;[\s\S]*width: 16px;/);
  });

  it("stacks the legacy chat composer instead of placing send beside the textarea", () => {
    expect(legacyParityCss).toMatch(/teacher-classroom-chat > \.inline-form[\s\S]*flex-direction: column;/);
    expect(legacyParityCss).toMatch(/teacher-classroom-chat > \.inline-form textarea[\s\S]*height: 70px;[\s\S]*border-radius: 10px;/);
    expect(legacyParityCss).toMatch(/teacher-classroom-chat > \.inline-form > \.button[\s\S]*background: #082427 !important;/);
  });

  it("uses the legacy tablet/mobile breakpoint instead of stacking the classroom", () => {
    expect(legacyParityCss).toContain("@media (max-width: 991px)");
    expect(legacyParityCss).toContain(".teacher-classroom-main-panel { right: 5px; left: 5px; }");
    expect(legacyParityCss).toContain(".academy-classroom-session { right: 5px; left: 5px; }");
    expect(legacyParityCss).toContain(".academy-classroom-toolbar { right: 0; }");
    expect(legacyParityCss).toMatch(/teacher-classroom-page \.teacher-classroom-shell \.teacher-classroom-live-panel \{[\s\S]*right: 5px !important;[\s\S]*left: 5px !important;[\s\S]*width: auto !important;[\s\S]*transform: translateX\(110%\) !important;/);
    expect(legacyParityCss).toMatch(/academy-classroom-page \.academy-classroom-session > \.academy-classroom-chat \{[\s\S]*right: 0 !important;[\s\S]*left: 0 !important;[\s\S]*width: auto !important;[\s\S]*transform: translateX\(110%\) !important;/);
    expect(legacyParityCss).toMatch(/teacher-classroom-page \.teacher-classroom-shell > \.teacher-classroom-sidebar,[\s\S]*width: 200px !important;[\s\S]*transform: translateX\(-110%\) !important;/);
  });

  it("copies the measured LMSCourse desktop offsets instead of approximating them with nested grids", () => {
    expect(legacyParityCss).toMatch(/teacher-classroom-sidebar,[\s\S]*academy-classroom-sidebar \{[\s\S]*top: var\(--lms-header-height\);[\s\S]*bottom: 10px;[\s\S]*left: 30px;[\s\S]*width: var\(--lms-side-width\);/);
    expect(legacyParityCss).toMatch(/teacher-classroom-main-panel \{[\s\S]*top: var\(--lms-header-height\);[\s\S]*right: 350px;[\s\S]*bottom: var\(--lms-toolbar-height\);[\s\S]*left: 250px;/);
    expect(legacyParityCss).toMatch(/teacher-classroom-live-panel \{[\s\S]*right: 30px;[\s\S]*bottom: 10px;[\s\S]*width: var\(--lms-live-width\);/);
    expect(legacyParityCss).toMatch(/academy-classroom-session \{[\s\S]*right: 30px;[\s\S]*bottom: 0;[\s\S]*left: 250px;/);
    expect(legacyParityCss).toMatch(/academy-classroom-session > \.academy-classroom-chat \{[\s\S]*right: 0;[\s\S]*bottom: 10px;[\s\S]*width: var\(--lms-live-width\);/);
  });

  it("keeps content and live communication as reversible overlay rails", () => {
    expect(legacyParityCss).toContain(".teacher-classroom-shell.is-menu-open > .teacher-classroom-sidebar");
    expect(legacyParityCss).toContain(".teacher-classroom-shell.is-live-open .teacher-classroom-live-panel");
    expect(legacyParityCss).toContain(".academy-classroom-shell.is-menu-open > .academy-classroom-sidebar");
    expect(legacyParityCss).toContain(".academy-classroom-shell.is-live-open .academy-classroom-session > .academy-classroom-chat");
    expect(teacherPage).toContain('if (nextOpen) setClassroomLiveBars((current) => ({ ...current, [session.id]: false }))');
    expect(teacherPage).toContain('if (nextOpen) setClassroomMenuPanels((current) => ({ ...current, [session.id]: false }))');
    expect(academyPage).toContain('if (nextOpen) setClassroomLiveBars((current) => ({ ...current, [item.enrollmentId]: false }))');
    expect(academyPage).toContain('if (nextOpen) setClassroomMenuPanels((current) => ({ ...current, [item.enrollmentId]: false }))');
  });

  it("exposes accessible content and live-rail toggles to both roles", () => {
    expect(teacherPage).toContain('aria-label="Mostrar u ocultar contenido del curso"');
    expect(teacherPage).toContain('aria-label="Mostrar u ocultar panel en vivo"');
    expect(academyPage).toContain('aria-label="Mostrar u ocultar contenido del curso"');
    expect(academyPage).toContain('aria-label="Mostrar u ocultar chat del aula"');
  });

  it("starts both responsive overlay rails collapsed like LMSCourse", () => {
    expect(teacherPage).toContain('classroomMenuPanels[session.id] === true ? " is-menu-open"');
    expect(academyPage).toContain('classroomMenuPanels[item.enrollmentId] === true ? " is-menu-open"');
  });

  it("matches the legacy compact landscape threshold", () => {
    expect(legacyParityCss).toContain("@media (orientation: landscape) and (max-width: 960px) and (max-height: 500px)");
  });

  it("keeps short viewport PGN and chat controls accessible", () => {
    expect(legacyParityCss).toContain("@media (max-width: 991px) and (max-height: 480px)");
    expect(legacyParityCss).toMatch(/teacher-classroom-chat textarea,[\s\S]*academy-classroom-chat textarea \{ min-height: 5rem; max-height: 7\.5rem; \}/);
  });
});

describe("AV-VIS-06 classroom modal and confirmation parity", () => {
  it("applies the legacy classroom dialog theme only inside classroom routes", () => {
    expect(feedbackDialog).toContain(".teacher-classroom-page, .academy-classroom-page");
    expect(feedbackDialog).toContain("feedback-dialog-classroom");
    expectCssFragment(appCss, "background:linear-gradient(145deg,#0d2630,#071820)");
    expectCssFragment(appCss, "background:linear-gradient(135deg,#1b944b,#0f6537)");
    expectCssFragment(appCss, "border:1px solid rgba(54,197,107,.52)");
  });

  it("keeps Cancel before the primary classroom confirmation action", () => {
    const cancel = feedbackDialog.indexOf("isQuestion && classroomTheme && <button ref={cancelAction}");
    const confirm = feedbackDialog.indexOf("<button ref={primaryAction}", cancel);
    expect(cancel).toBeGreaterThan(-1);
    expect(confirm).toBeGreaterThan(cancel);
  });

  it("uses the exact legacy variation deletion confirmation", () => {
    expect(classroomBoard).toContain("feedback.confirm('Eliminar variante', '¿Estás seguro de eliminar esta variante?', { confirmLabel: 'Eliminar', cancelLabel: 'Cancelar' })");
  });

  it("copies the legacy FEN and board-configuration dialog surface", () => {
    expectCssFragment(appCss, "classroom-fen-dialog { width:min(72rem,calc(100vw - 4rem));");
    expectCssFragment(appCss, "background:linear-gradient(145deg,#0d2630,#071820)");
    expectCssFragment(appCss, ".classroom-fen-dialog > header { padding:1rem 1.25rem; border:0; background:linear-gradient(135deg,#1b944b,#0f6537); }");
    expectCssFragment(appCss, "background:#0a1c24; color:#fff; font-size:1.25rem");
  });

  it("uses the flat legacy results card and mobile viewport limits", () => {
    expect(resultsCss).toContain("width: min(720px, calc(100vw - 32px))");
    expect(resultsCss).toContain("max-height: calc(100vh - 64px)");
    expect(resultsCss).toContain("background: #1f1f1f");
    expectCssFragment(appCss, "max-height:calc(100dvh - 1rem); overflow-y:auto");
  });
});
