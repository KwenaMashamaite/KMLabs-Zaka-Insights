import { ApiResponse, AuthSignInResponse, AuthTokenResponse } from '../models/AuthApiTypes';
import { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { AppError } from '../../../shared/errors/AppError';
import { safeServerMessage } from '../../../shared/errors/errors';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import { ApiHttpResponse } from '../../../shared/http/models/ApiHttpResponse';
import { createPublicApiHttpClient } from '../../../shared/http/apiHttpClientFactory';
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
  public constructor(private readonly httpClient: ApiHttpClient) {}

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
      await this.post<AuthTokenResponse>('/api/auth/mobile/verify-email', request, signal),
      'Email verification did not return a session.',
    );
  }

  public async login(
    request: { email: string; password: string },
    signal: AbortSignal,
  ): Promise<AuthSignInResponse> {
    return this.requireData(
      await this.post<AuthSignInResponse>('/api/auth/mobile/login', request, signal),
      'Sign-in did not return a result.',
    );
  }

  public async getGoogleAvailability(signal: AbortSignal): Promise<boolean> {
    const response = await this.request<boolean>('/api/auth/mobile/google/availability', 'GET', undefined, signal);
    return response.data === true;
  }

  public async googleLogin(
    request: { idToken: string },
    signal: AbortSignal,
  ): Promise<AuthSignInResponse> {
    return this.requireData(
      await this.post<AuthSignInResponse>('/api/auth/mobile/google', request, signal),
      'Google sign-in did not return a result.',
    );
  }

  public async googleRegister(
    request: { idToken: string },
    signal: AbortSignal,
  ): Promise<AuthSignInResponse> {
    return this.requireData(
      await this.post<AuthSignInResponse>('/api/auth/mobile/google/register', request, signal),
      'Google registration did not return a result.',
    );
  }

  public async verifySignInOtp(
    request: { otpChallengeId: string; code: string },
    signal: AbortSignal,
  ): Promise<AuthTokenResponse> {
    return this.requireData(
      await this.post<AuthTokenResponse>('/api/auth/mobile/verify-sign-in-otp', request, signal),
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

  public async refresh(refreshToken: string, signal: AbortSignal): Promise<AuthTokenResponse> {
    return this.requireData(
      await this.post<AuthTokenResponse>('/api/auth/mobile/refresh', { refreshToken }, signal),
      'The renewed session could not be read. Try reconnecting.',
    );
  }

  public async logout(refreshToken: string, signal: AbortSignal): Promise<void> {
    await this.post<unknown>('/api/auth/mobile/logout', { refreshToken }, signal);
  }

  private post<T>(path: string, body: unknown, signal: AbortSignal): Promise<ApiResponse<T>> {
    return this.request<T>(path, 'POST', body, signal);
  }

  private async request<T>(
    path: string,
    method: 'GET' | 'POST',
    body: unknown,
    signal: AbortSignal,
  ): Promise<ApiResponse<T>> {
    try {
      const response = await this.httpClient.request(path, method, body, signal);
      const payload = await this.readResponse<T>(response);

      if (!response.ok || !payload.success) {
        throw new AuthApiError(safeServerMessage(payload.message) || 'The request could not be completed.', response.status);
      }

      return payload;
    } catch (error) {
      if (error instanceof Error && error.name === 'AbortError') {
        throw error;
      }

      if (error instanceof AuthApiError || error instanceof AppError) {
        throw error;
      }

      if (error instanceof ApiHttpError) {
        throw new AuthApiError(error.message, error.statusCode);
      }

      throw new AuthApiError(
        'The request could not be completed.',
        0,
      );
    }
  }

  private async readResponse<T>(response: ApiHttpResponse): Promise<ApiResponse<T>> {
    const raw = response.body;
    const normalized = raw.replace(/^\uFEFF/, '').trim();

    if (!normalized) {
      return { success: response.ok, message: response.statusText };
    }

    try {
      const parsed = JSON.parse(normalized) as Partial<ApiResponse<T>> | null;
      if (!parsed || typeof parsed.success !== 'boolean') throw new Error('Invalid response envelope.');
      return { success: parsed.success, message: typeof parsed.message === 'string' ? parsed.message : '', data: parsed.data };
    } catch {
      throw new AuthApiError('The server returned an unreadable response. Try again.', response.ok ? 502 : response.status);
    }
  }

  private requireData<T>(response: ApiResponse<T>, message: string): T {
    if (response.data == null) {
      throw new AuthApiError(message, 200);
    }

    return response.data;
  }
}

export const authApiClient = new AuthApiClient(createPublicApiHttpClient());
