import { describe, expect, it } from "vitest";
import { COURSE_ACTIVITY_TYPES, getCourseActivityType } from "./courseActivityTypes";

describe("course activity types", () => {
  it("exposes the exact legacy catalog and routes only board to the board tool", () => {
    expect(COURSE_ACTIVITY_TYPES.map((item) => item.code)).toEqual([
      "board", "video", "lesson", "test", "resource", "homework", "forum",
    ]);
    expect(COURSE_ACTIVITY_TYPES.filter((item) => item.tool === "board").map((item) => item.code)).toEqual(["board"]);
    expect(COURSE_ACTIVITY_TYPES.filter((item) => item.tool === "content")).toHaveLength(6);
  });

  it("resolves persisted codes case-insensitively", () => {
    expect(getCourseActivityType("LESSON").name).toBe("Lección");
    expect(getCourseActivityType("forum").tool).toBe("content");
  });
});
