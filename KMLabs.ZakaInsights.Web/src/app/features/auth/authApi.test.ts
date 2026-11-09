import { afterEach, describe, expect, it, vi } from "vitest";

import { authApi } from "./authApi";

describe("authApi", () => {
  afterEach(() => vi.unstubAllGlobals());

  it("forwards every login field and returns an OTP challenge", async () => {
    const challenge = {
      requiresOtp: true,
      maskedEmail: "j***@example.com",
      otpChallengeId: "challenge-1",
      otpExpiresAt: "2030-01-01T00:05:00Z",
      otpCodeLength: 6,
      token: null,
    };
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(
        JSON.stringify({
          success: true,
          message: "Sign-in code sent.",
          data: challenge,
        }),
        {
          status: 200,
          headers: { "Content-Type": "application/json" },
        },
      ),
    );
    vi.stubGlobal("fetch", fetchMock);

    await expect(
      authApi.login("jane@example.com", "Secure123!"),
    ).resolves.toEqual(challenge);
    expect(
      JSON.parse((fetchMock.mock.calls[0][1] as RequestInit).body as string),
    ).toEqual({
      email: "jane@example.com",
      password: "Secure123!",
    });
  });
});
