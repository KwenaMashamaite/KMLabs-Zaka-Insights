import { API_BASE_URL } from '../../../config/apiConfig';
import { ApiResponse, AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';
import { IAuthApiClient } from './IAuthApiClient';

export class AuthApiError extends Error {
  public readonly statusCode: number;

  public constructor(message: string, statusCode: number) {
    super(message);
    this.name = 'AuthApiError';
    this.statusCode = statusCode;
  }
}

export class AuthApiClient implements IAuthApiClient {
  public async register(
    request: { name: string; surname: string; email: string; password: string },
    signal: AbortSignal,
  ): Promise<string> {
    const response = await this.post<object>('/api/auth/register', request, signal);
    return response.message;
  }

  public async verifyEmail(
    request: { email: string; code: string },
    signal: AbortSignal,
  ): Promise<AuthTokenResponse> {
    return this.requireData(
      await this.post<AuthTokenResponse>('/api/auth/verify-email', request, signal),
      'Email verification did not return a session.',
    );
  }

  public async login(
    request: { email: string; password: string },
    signal: AbortSignal,
  ): Promise<AuthSignInResponse> {
    return this.requireData(
      await this.post<AuthSignInResponse>('/api/auth/login', request, signal),
      'Sign-in did not return a result.',
    );
  }

  public async googleLogin(
    request: { idToken: string },
    signal: AbortSignal,
  ): Promise<AuthSignInResponse> {
    return this.requireData(
      await this.post<AuthSignInResponse>('/api/auth/google', request, signal),
      'Google sign-in did not return a result.',
    );
  }

  public async googleRegister(
    request: { idToken: string },
    signal: AbortSignal,
  ): Promise<AuthSignInResponse> {
    return this.requireData(
      await this.post<AuthSignInResponse>('/api/auth/google/register', request, signal),
      'Google registration did not return a result.',
    );
  }

  public async verifySignInOtp(
    request: { otpChallengeId: string; code: string },
    signal: AbortSignal,
  ): Promise<AuthTokenResponse> {
    return this.requireData(
      await this.post<AuthTokenResponse>('/api/auth/verify-sign-in-otp', request, signal),
      'OTP verification did not return a session.',
    );
  }

  public async resendSignInOtp(
    request: { otpChallengeId: string },
    signal: AbortSignal,
  ): Promise<AuthSignInResponse> {
    return this.requireData(
      await this.post<AuthSignInResponse>('/api/auth/resend-sign-in-otp', request, signal),
      'The API did not return a refreshed OTP challenge.',
    );
  }

  public async requestPasswordReset(request: { email: string }, signal: AbortSignal): Promise<string> {
    const response = await this.post<object>('/api/auth/password-reset/request', request, signal);
    return response.message;
  }

  public async resetPassword(
    request: { email: string; code: string; password: string },
    signal: AbortSignal,
  ): Promise<string> {
    const response = await this.post<object>('/api/auth/password-reset/confirm', request, signal);
    return response.message;
  }

  private async post<T>(path: string, body: unknown, signal: AbortSignal): Promise<ApiResponse<T>> {
    let response: Response;

    try {
      response = await fetch(this.buildApiUrl(path), {
        method: 'POST',
        headers: {
          Accept: 'application/json',
          'Content-Type': 'application/json',
          'ngrok-skip-browser-warning': 'true',
        },
        body: JSON.stringify(body),
        signal,
      });
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') {
        throw error;
      }

      throw new AuthApiError(
        `Unable to reach ZakaInsights API at ${API_BASE_URL}. Check that the API is running and reachable from the phone.`,
        0,
      );
    }

    const payload = await this.readResponse<T>(response);

    if (!response.ok || !payload.success) {
      throw new AuthApiError(payload.message || 'The request could not be completed.', response.status);
    }

    return payload;
  }

  private async readResponse<T>(response: Response): Promise<ApiResponse<T>> {
    const raw = await response.text();
    const normalized = raw.replace(/^\uFEFF/, '').trim();

    if (!normalized) {
      return { success: response.ok, message: response.statusText };
    }

    try {
      return JSON.parse(normalized) as ApiResponse<T>;
    } catch {
      const contentType = response.headers.get('content-type') ?? '';
      const isHtml = contentType.includes('text/html') || normalized.startsWith('<');

      if (isHtml) {
        throw new AuthApiError(
          `The API returned an HTML response (HTTP ${response.status}). Check that the ngrok tunnel is still running and points to the API.`,
          response.status,
        );
      }

      throw new AuthApiError(
        `The API returned an invalid response (HTTP ${response.status}).`,
        response.status,
      );
    }
  }

  private buildApiUrl(path: string): string {
    const separator = path.includes('?') ? '&' : '?';
    return `${API_BASE_URL}${path}${separator}ngrok-skip-browser-warning=true`;
  }

  private requireData<T>(response: ApiResponse<T>, message: string): T {
    if (response.data == null) {
      throw new AuthApiError(message, 200);
    }

    return response.data;
  }
}

export const authApiClient = new AuthApiClient();
