import { beforeEach, describe, expect, it, vi } from "vitest";

const { post } = vi.hoisted(() => ({ post: vi.fn() }));

vi.mock("../../infrastructure/http/apiClient", () => ({
  apiClient: { post },
}));

import { authApi } from "./authApi";

describe("authApi.uploadAvatar", () => {
  beforeEach(() => {
    post.mockReset();
    post.mockResolvedValue({ data: { userId: "player-1" } });
  });

  it("sends the managed avatar as multipart form data", async () => {
    const file = new File(
      [new Uint8Array([255, 216, 255, 224])],
      "avatar.jpg",
      { type: "image/jpeg" },
    );

    await authApi.uploadAvatar(file);

    expect(post).toHaveBeenCalledWith(
      "/session/avatar",
      expect.any(FormData),
      { headers: { "Content-Type": "multipart/form-data" } },
    );
    const form = post.mock.calls[0][1] as FormData;
    expect(form.get("avatar")).toBe(file);
  });
});
