import { describe, expect, it } from "vitest";
import { classroomLoadFailure } from "./classroomAccessState";

describe("classroomLoadFailure", () => {
  it("distinguishes an authorization rejection from a connectivity failure", () => {
    expect(classroomLoadFailure({ response: { status: 403 } })).toBe("denied");
    expect(classroomLoadFailure({ response: { status: 500 } })).toBe("unavailable");
    expect(classroomLoadFailure(new Error("offline"))).toBe("unavailable");
  });
});
