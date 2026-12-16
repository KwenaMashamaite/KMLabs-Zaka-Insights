import type { AgentToolPermissionsSettings, SaveAgentPermissionsRequest } from '../models/AgentToolPermissionsSettings';
import { knownDeliveryValidation } from '../viewmodels/schedulePreferences';
import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { PreferencePath, PreferenceValues } from '../models/SettingsEditorDefinition';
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

  public async getPreferences(path: PreferencePath, signal: AbortSignal): Promise<PreferenceValues> {
    const settings = await this.get<PreferenceValues>('/api/settings/' + path, signal);
    if (path !== 'budget-document-delivery') return settings;
    const email = await this.get<{ generatedReportEmailsEnabled: boolean }>('/api/settings/notifications', signal);
    if (typeof email.generatedReportEmailsEnabled !== 'boolean') throw new Error('Email preferences were not returned.');
    return { ...settings, generatedReportEmailsEnabled: email.generatedReportEmailsEnabled };
  }

  public async savePreferences(path: PreferencePath, values: unknown, signal: AbortSignal): Promise<PreferenceValues> {
    return this.get<PreferenceValues>('/api/settings/' + path, signal, values);
  }

  public async getAgentToolPermissions(signal: AbortSignal, request?: SaveAgentPermissionsRequest): Promise<AgentToolPermissionsSettings> {
    const result = await this.get<AgentToolPermissionsSettings>('/api/settings/ai/permissions', signal, request);
    if (!Array.isArray(result.capabilities) || result.capabilities.some(capability =>
      typeof capability?.key !== 'string' || typeof capability.name !== 'string' || !Array.isArray(capability.subAreas) ||
      capability.subAreas.some(area => typeof area?.key !== 'string' || typeof area.name !== 'string' ||
        typeof area.canRead !== 'boolean' || typeof area.canWrite !== 'boolean' || !Array.isArray(area.operations) ||
        area.operations.some(operation => typeof operation?.key !== 'string' || typeof operation.name !== 'string' ||
          (operation.kind !== 'read' && operation.kind !== 'write') || typeof operation.isAllowed !== 'boolean')))) {
      throw new Error('Tool permissions were not returned.');
    }
    return result;
  }

  private async get<T>(path: string, signal: AbortSignal, values?: unknown): Promise<T> {
    const response = await this.http.request(path, values === undefined ? 'GET' : 'PUT', values, signal);
    if (!response.ok) {
      if (response.status === 400 && path.endsWith('/budget-document-delivery')) {
        let copy: string | undefined;
        try { copy = knownDeliveryValidation(JSON.parse(response.body.replace(/^\uFEFF/, '')).message); } catch { /* Invalid response. */ }
        if (copy) throw new BudgetDeliveryValidationError(copy);
      }
      throw new ApiHttpError('Settings could not be loaded.', response.status);
    }
    const payload: { success?: boolean; data?: T } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload?.success !== true || payload.data == null) throw new Error('Settings were not returned.');
    return payload.data;
  }
}

export class BudgetDeliveryValidationError extends Error {}
