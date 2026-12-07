import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { describe, expect, it } from "vitest";

const styles = readFileSync(resolve(process.cwd(), "src/routes/MessagesPage.css"), "utf8");

describe("MessagesPage visual contract", () => {
  it("uses the desktop workspace width and a two-column notification grid", () => {
    expect(styles).toContain("width:min(1500px,calc(100% - 48px))");
    expect(styles).toContain("grid-template-columns:repeat(2,minmax(0,1fr))");
    expect(styles).toContain("min-height:104px");
  });

  it("collapses notifications and navigation responsively", () => {
    expect(styles).toContain("@media (max-width:1100px)");
    expect(styles).toContain(".messages-page .social-activity .notification-list { grid-template-columns:1fr; }");
    expect(styles).toContain("@media (max-width:760px)");
    expect(styles).toContain("grid-template-columns:repeat(2,minmax(0,1fr))");
  });
});
