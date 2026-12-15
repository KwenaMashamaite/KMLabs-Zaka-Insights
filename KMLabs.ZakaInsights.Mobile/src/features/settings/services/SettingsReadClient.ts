import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { SettingsSectionId } from '../models/SettingsSectionId';

const paths: Partial<Record<SettingsSectionId, string>> = {
  notifications: 'notifications', financial: 'financial', reports: 'budget-document-delivery',
  ai: 'ai', security: 'document-password',
};

export class SettingsReadClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public async getAvailability(signal: AbortSignal): Promise<ReadonlySet<string>> {
    const [features, ai] = await Promise.all([
      this.get<{ name: string; enabled: boolean }[]>('/api/features', signal),
      this.get<{ persistentChatHistoryEnabled: boolean }>('/api/settings/ai', signal),
    ]);
    if (!Array.isArray(features) || features.some((flag) => !flag || typeof flag.name !== 'string' || typeof flag.enabled !== 'boolean')
      || !ai || typeof ai.persistentChatHistoryEnabled !== 'boolean') throw new Error('Settings availability was not returned.');
    return new Set([...features.filter((flag) => flag.enabled).map((flag) => flag.name),
      ...(ai.persistentChatHistoryEnabled ? ['PersistentChatHistory'] : [])]);
  }

  public async getSection(section: SettingsSectionId, signal: AbortSignal): Promise<Record<string, unknown>> {
    const path = paths[section];
    if (!path) return {};
    const data = await this.get<Record<string, unknown>>('/api/settings/' + path, signal);
    if (!data || typeof data !== 'object' || Array.isArray(data)) throw new Error('Settings were not returned.');
    return data;
  }

  private async get<T>(path: string, signal: AbortSignal): Promise<T> {
    const response = await this.http.request(path, 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Settings could not be loaded.', response.status);
    const payload: { success?: boolean; data?: T } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload?.success !== true || payload.data == null) throw new Error('Settings were not returned.');
    return payload.data;
  }
}
