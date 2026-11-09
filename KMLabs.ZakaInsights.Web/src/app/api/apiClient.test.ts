import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  ApiError,
  api,
  getStoredSession,
  storeSession,
  type StoredSession,
} from "./apiClient";

const session: StoredSession = {
  accessToken: "secure-test-token",
  expiresAt: "2030-01-01T00:00:00Z",
  profile: {
    id: "customer-1",
    name: "Jane",
    surname: "Doe",
    email: "jane@example.com",
    emailVerified: true,
  },
};

describe("apiClient", () => {
  beforeEach(() => {
    window.sessionStorage.clear();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("persists the session only in session storage", () => {
    storeSession(session);

    expect(getStoredSession()).toEqual(session);
    expect(window.localStorage.length).toBe(0);
  });

  it("sends the bearer token and unwraps successful API envelopes", async () => {
    storeSession(session);
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(
        JSON.stringify({
          success: true,
          message: "Loaded.",
          data: [{ id: 42 }],
        }),
        {
          status: 200,
          headers: { "Content-Type": "application/json" },
        },
      ),
    );
    vi.stubGlobal("fetch", fetchMock);

    const result = await api.get<Array<{ id: number }>>("/api/example");

    expect(result).toEqual([{ id: 42 }]);
    const request = fetchMock.mock.calls[0][1] as RequestInit;
    expect(new Headers(request.headers).get("Authorization")).toBe(
      "Bearer secure-test-token",
    );
  });

  it("surfaces the API message and validation fields", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({
            success: false,
            message: "The request is invalid.",
            data: { Email: ["Email is required."] },
          }),
          { status: 400, headers: { "Content-Type": "application/json" } },
        ),
      ),
    );

    const error = await api
      .post("/api/example", {})
      .catch((caught: unknown) => caught);

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({
      message: "The request is invalid.",
      status: 400,
      validationErrors: { Email: ["Email is required."] },
    });
  });

  it("clears the local session when the API rejects authorization", async () => {
    storeSession(session);
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({
            success: false,
            message: "Session expired.",
            data: null,
          }),
          {
            status: 401,
            headers: { "Content-Type": "application/json" },
          },
        ),
      ),
    );

    await expect(api.get("/api/private")).rejects.toMatchObject({
      status: 401,
    });
    expect(getStoredSession()).toBeNull();
  });
});
