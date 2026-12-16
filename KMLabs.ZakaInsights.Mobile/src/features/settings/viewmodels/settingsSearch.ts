import type { SettingsSectionId } from '../models/SettingsSectionId';
import type { SettingsEditorId } from './settingsEditors';

type ResultDestination = { type: 'editor'; id: SettingsEditorId } | { type: 'section'; id: SettingsSectionId } | { type: 'tokens' } | { type: 'permissions' };
interface Result {
  label: string;
  section: string;
  detail: string;
  destination: ResultDestination;
  feature?: string;
}

const editor = (id: SettingsEditorId, section: string, label: string, detail: string, feature?: string): Result =>
  ({ label, section, detail, destination: { type: 'editor', id }, feature });

const results: Result[] = [
  { label: 'Inactivity timeout', section: 'App timeout', detail: 'Automatic sign-out session idle expiration inactivity duration', destination: { type: 'section', id: 'session' } },
  { label: 'App theme', section: 'Appearance', detail: 'Light dark follow device system appearance', destination: { type: 'section', id: 'appearance' } },
  { label: 'Document password', section: 'Document security', detail: 'Change reset recovery PDF protection OTP', destination: { type: 'section', id: 'security' } },
  { label: 'Personal access tokens', section: 'API access', detail: 'PAT API create revoke replace integrations', destination: { type: 'tokens' } },
  editor('email', 'Notifications', 'Email preferences', 'Optional notifications and report emails'),
  editor('email', 'Notifications', 'Payslip reminder emails', 'Payslip upload reminder email category'),
  editor('email', 'Notifications', 'Budget period updates', 'New budget period notification emails'),
  editor('email', 'Notifications', 'Budget finalisation updates', 'Budget finalization emails and confirmation'),
  editor('email', 'Notifications', 'Generated budget report emails', 'Automatic email reports preference'),
  editor('payslipSchedule', 'Notifications', 'Payslip and budget reminder schedule', 'Day of month time repeat maximum reminders'),
  editor('transactions', 'Financial data', 'Internal transfer matching', 'Transfers between accounts at the same bank'),
  editor('transactions', 'Financial data', 'Cross-bank transfer matching', 'Transfers across different banks'),
  editor('transactions', 'Financial data', 'Unprocessed transactions', 'Show transactions still awaiting processing'),
  editor('budgetDelivery', 'Report delivery', 'Scheduled budget report delivery', 'Day time default custom schedule'),
  editor('reportGeneration', 'Report delivery', 'Interim reports', 'Active budget progress report generation'),
  editor('reportGeneration', 'Report delivery', 'Spending comparison', 'Spending analysis period previous month and longer trends'),
  editor('reportGeneration', 'Report delivery', 'Savings account health', 'Savings history and contribution comparison period'),
  editor('reportSections', 'Report delivery', 'Included report sections', 'Budget report content'),
  editor('reportSections', 'Report delivery', 'Income breakdown', 'Include income in budget reports'),
  editor('reportSections', 'Report delivery', 'Transactions breakdown', 'Include transaction details and spending in budget reports'),
  editor('reportSections', 'Report delivery', 'Savings breakdown', 'Include savings in budget reports'),
  editor('reportSections', 'Report delivery', 'Benefits', 'Include employer benefits in budget reports'),
  editor('reportSections', 'Report delivery', 'AI insights', 'Advanced budget reports AI-generated recommendations', 'AdvancedBudgetReports'),
  { label: 'Chat tool permissions', section: 'AI preferences', detail: 'Read write permissions capabilities individual operations', destination: { type: 'permissions' } },
  editor('aiFeatures', 'AI preferences', 'Financial guidance', 'AI financial advisor advice'),
  editor('aiFeatures', 'AI Chat', 'Show assistant activity', 'Progress while the assistant works on a response'),
  editor('aiFeatures', 'AI preferences', 'External research', 'Search public up-to-date sources'),
  editor('chatDictation', 'AI preferences', 'After voice input', 'Financial Chat microphone dictation review automatically send'),
  editor('chatWriteDecisions', 'AI preferences', 'Manual approval decision style', 'Individual or bulk approval group'),
  editor('chatWriteApproval', 'AI preferences', 'Chat write approval', 'Manual approval auto approve proposed changes'),
  editor('chatPublicWebSearch', 'AI preferences', 'Public web search', 'Look up information from the public internet'),
  editor('chatFollowUp', 'AI preferences', 'Follow-ups during a response', 'queue send immediately interrupt active response'),
  editor('chatOpening', 'AI preferences', 'When Financial chat opens', 'New chat last chat startup reopen saved conversation'),
  editor('chatContext', 'AI preferences', 'Chat context', 'Financial Chat model history recent-message sliding window effective strategy'),
  editor('chatRetention', 'AI preferences', 'Financial chat history retention', 'Keep saved conversations and chat privacy', 'PersistentChatHistory'),
];

const normalise = (value: string) => value.toLowerCase().replace(/[^\p{L}\p{N}]+/gu, ' ').trim();
export function searchIndividualSettings(query: string, features: ReadonlySet<string>): Result[] {
  const normalized = normalise(query);
  if (!normalized) return [];
  const words = normalized.split(' ');
  return results.filter((item) => (!item.feature || features.has(item.feature))
    && words.every((word) => normalise(item.label + ' ' + item.section + ' ' + item.detail).includes(word)))
    .sort((a, b) => Number(normalise(b.label).startsWith(normalized)) - Number(normalise(a.label).startsWith(normalized)));
}
