const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? "").replace(/\/$/, "");
const sessionStorageKey = "zakainsights-auth-session";

export interface ApiResponse<T> {
  readonly success: boolean;
  readonly message: string;
  readonly data: T;
}

export interface StoredSession {
  readonly accessToken: string;
  readonly expiresAt: string;
  readonly profile: AuthProfile;
}

export interface AuthProfile {
  readonly id: string;
  readonly name: string;
  readonly surname: string;
  readonly email: string;
  readonly emailVerified: boolean;
}

export class ApiError extends Error {
  public constructor(
    message: string,
    public readonly status: number,
    public readonly validationErrors?: Record<string, readonly string[]>,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

export function getStoredSession(): StoredSession | null {
  const serialized = window.sessionStorage.getItem(sessionStorageKey);
  if (!serialized) {
    return null;
  }

  try {
    return JSON.parse(serialized) as StoredSession;
  } catch {
    window.sessionStorage.removeItem(sessionStorageKey);
    return null;
  }
}

export function storeSession(session: StoredSession | null) {
  if (session) {
    window.sessionStorage.setItem(sessionStorageKey, JSON.stringify(session));
  } else {
    window.sessionStorage.removeItem(sessionStorageKey);
  }
  window.dispatchEvent(new Event("zakainsights-session-changed"));
}

async function readPayload(response: Response): Promise<unknown> {
  const contentType = response.headers.get("content-type") ?? "";
  return contentType.includes("application/json")
    ? response.json().catch(() => null)
    : null;
}

function messageFrom(payload: unknown, fallback: string) {
  if (!payload || typeof payload !== "object") {
    return fallback;
  }

  const candidate = payload as {
    message?: string;
    detail?: string;
    data?: unknown;
    errors?: unknown;
  };
  if (candidate.message) {
    return candidate.message;
  }
  if (candidate.detail) {
    return candidate.detail;
  }

  const errors = (candidate.data ?? candidate.errors) as
    Record<string, readonly string[]> | undefined;
  return errors
    ? (Object.values(errors).flat().find(Boolean) ?? fallback)
    : fallback;
}

export async function apiRequest<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const session = getStoredSession();
  const headers = new Headers(init.headers);
  if (session?.accessToken) {
    headers.set("Authorization", `Bearer ${session.accessToken}`);
  }
  if (init.body && !(init.body instanceof FormData)) {
    headers.set("Content-Type", "application/json");
  }

  let response: Response;
  try {
    response = await fetch(
      `${apiBaseUrl}${path.startsWith("/") ? path : `/${path}`}`,
      {
        ...init,
        headers,
      },
    );
  } catch {
    throw new ApiError(
      "Unable to reach ZakaInsights. Check your connection and try again.",
      0,
    );
  }

  if (response.status === 401) {
    storeSession(null);
  }

  const payload = await readPayload(response);
  if (!response.ok) {
    const envelope = payload as {
      data?: Record<string, readonly string[]>;
    } | null;
    throw new ApiError(
      messageFrom(payload, "The request could not be completed."),
      response.status,
      envelope?.data,
    );
  }

  if (!payload || typeof payload !== "object" || !("success" in payload)) {
    throw new ApiError(
      "ZakaInsights returned an invalid response.",
      response.status,
    );
  }

  const envelope = payload as ApiResponse<T>;
  if (!envelope.success) {
    throw new ApiError(
      envelope.message || "The request could not be completed.",
      response.status,
    );
  }
  return envelope.data;
}

export const api = {
  get: <T>(path: string, signal?: AbortSignal) =>
    apiRequest<T>(path, { method: "GET", signal }),
  post: <T>(path: string, body?: unknown, signal?: AbortSignal) =>
    apiRequest<T>(path, {
      method: "POST",
      body: body === undefined ? undefined : JSON.stringify(normalizeTransferRuleBody(path, body)),
      signal,
    }),
  put: <T>(path: string, body: unknown, signal?: AbortSignal) =>
    apiRequest<T>(path, { method: "PUT", body: JSON.stringify(normalizeTransferRuleBody(path, body)), signal }),
  delete: <T>(path: string, signal?: AbortSignal) =>
    apiRequest<T>(path, { method: "DELETE", signal }),
  upload: <T>(path: string, form: FormData, signal?: AbortSignal) =>
    apiRequest<T>(path, { method: "POST", body: form, signal }),
};

function normalizeTransferRuleBody(path: string, body: unknown) {
  if (!path.endsWith("/transfer-rules") && !path.match(/\/transfer-rules\/\d+$/)) {
    return body;
  }
  if (!body || typeof body !== "object" || !("type" in body)) {
    return body;
  }
  const request = body as { type?: unknown } & Record<string, unknown>;
  return { ...request, type: request.type === 1 ? 0 : 1 };
}

export async function rawApiRequest<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const session = getStoredSession();
  const headers = new Headers(init.headers);
  if (session?.accessToken)
    headers.set("Authorization", `Bearer ${session.accessToken}`);
  if (init.body && !(init.body instanceof FormData))
    headers.set("Content-Type", "application/json");
  const response = await fetch(`${apiBaseUrl}${path}`, { ...init, headers });
  const payload = await readPayload(response);
  if (!response.ok)
    throw new ApiError(
      messageFrom(payload, "The request could not be completed."),
      response.status,
    );
  return payload as T;
}

export async function download(path: string, fallbackFileName: string) {
  const session = getStoredSession();
  const response = await fetch(`${apiBaseUrl}${path}`, {
    headers: session
      ? { Authorization: `Bearer ${session.accessToken}` }
      : undefined,
  });
  if (!response.ok) {
    throw new ApiError(
      "The document could not be downloaded.",
      response.status,
    );
  }
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fallbackFileName;
  anchor.click();
  URL.revokeObjectURL(url);
}

export async function preview(path: string) {
  const session = getStoredSession();
  const response = await fetch(`${apiBaseUrl}${path}`, {
    headers: session
      ? { Authorization: `Bearer ${session.accessToken}` }
      : undefined,
  });
  if (!response.ok)
    throw new ApiError("The document could not be opened.", response.status);
  const url = URL.createObjectURL(await response.blob());
  window.open(url, "_blank", "noopener,noreferrer");
  window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
}
