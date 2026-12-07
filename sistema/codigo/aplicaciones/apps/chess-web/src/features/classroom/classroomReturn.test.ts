import { describe, expect, it } from "vitest";
import { classroomPathWithReturn, safeClassroomReturnPath } from "./classroomReturn";

describe("classroom return navigation", () => {
  it("preserves a local origin path and its query string", () => {
    expect(classroomPathWithReturn("/academias/aula/enrollment-1", "/academias?oferta=group-1"))
      .toBe("/academias/aula/enrollment-1?returnUrl=%2Facademias%3Foferta%3Dgroup-1");
    expect(safeClassroomReturnPath("/academias?oferta=group-1", "/academias"))
      .toBe("/academias?oferta=group-1");
  });

  it("rejects external, protocol-relative and backslash return targets", () => {
    expect(safeClassroomReturnPath("https://evil.example/", "/academias")).toBe("/academias");
    expect(safeClassroomReturnPath("//evil.example/", "/academias")).toBe("/academias");
    expect(safeClassroomReturnPath("/academias\\evil", "/academias")).toBe("/academias");
  });
});
