import type { SettingsSectionId } from '../models/SettingsSectionId';
import type { SettingsEditorId } from './settingsEditors';

type PanelChild = Exclude<SettingsEditorId, 'chatRetention'> | 'appearance' | 'session' | 'security' | 'access' | 'permissions' | 'history';
export type SettingsPanel = 'general' | 'notifications' | 'financial' | 'reports' | 'ai' | 'security' | 'access';
type Option = { label: string; value: PanelChild };
export const settingsPanels: Record<SettingsPanel, { label: string; options: [Option, ...Option[]] }> = {
  general: { label: 'General', options: [{ label: 'Appearance', value: 'appearance' }, { label: 'App timeout', value: 'session' }] },
  notifications: { label: 'Notifications', options: [{ label: 'Email preferences', value: 'email' },
    { label: 'Reminder schedule', value: 'payslipSchedule' }, { label: 'Budget delivery', value: 'budgetDelivery' }] },
  financial: { label: 'Financial data', options: [{ label: 'Transactions', value: 'transactions' }] },
  reports: { label: 'Reports', options: [{ label: 'Delivery', value: 'budgetDelivery' }, { label: 'Generation', value: 'reportGeneration' },
    { label: 'Included sections', value: 'reportSections' }] },
  ai: { label: 'AI Chat', options: [{ label: 'General', value: 'aiFeatures' }, { label: 'Permissions', value: 'permissions' },
    { label: 'History', value: 'history' }, { label: 'Context', value: 'chatContext' },
    { label: 'Approvals', value: 'chatWriteApproval' }, { label: 'Decision style', value: 'chatWriteDecisions' },
    { label: 'Web search', value: 'chatPublicWebSearch' }, { label: 'Follow-ups', value: 'chatFollowUp' },
    { label: 'Chat opening', value: 'chatOpening' }, { label: 'Dictation', value: 'chatDictation' }] },
  security: { label: 'Document security', options: [{ label: 'Document password', value: 'security' }] },
  access: { label: 'API access', options: [{ label: 'Personal access tokens', value: 'access' }] },
};

export type SettingsSelection = { panel: SettingsPanel; child: PanelChild };

type Destination = { type: 'editor'; id: SettingsEditorId } | { type: 'section'; id: SettingsSectionId } | { type: 'tokens' } | { type: 'permissions' };
export function settingsPanelFor(destination: Destination): SettingsSelection {
  if (destination.type === 'tokens') return { panel: 'access', child: 'access' };
  if (destination.type === 'permissions') return { panel: 'ai', child: 'permissions' };
  if (destination.type === 'section') {
    if (destination.id === 'appearance' || destination.id === 'session') return { panel: 'general', child: destination.id };
    return { panel: destination.id, child: settingsPanels[destination.id].options[0].value };
  }
  const child = destination.id === 'chatRetention' ? 'history' : destination.id;
  const panel = (Object.keys(settingsPanels) as SettingsPanel[]).find((key) => key !== 'notifications' && settingsPanels[key].options.some(({ value }) => value === child)) ?? 'notifications';
  return { panel, child };
}
