import type { SettingsSectionId } from '../models/SettingsSectionId';

interface SettingDirectoryEntry {
  id: SettingsSectionId;
  title: string;
  summary: string;
  description: string;
  options: { label: string; field?: string; feature?: string }[];
}

const sections: SettingDirectoryEntry[] = [
  { id: 'appearance', title: 'Appearance', summary: 'App theme and system appearance', description: 'Choose light or dark mode, or follow your device.', options: [{ label: 'System theme' }] },
  { id: 'notifications', title: 'Notifications', summary: 'Optional email and reminders', description: 'Choose which emails and reminders you receive.', options: [
    { label: 'Payslip upload reminders', field: 'paySlipUploadRemindersEnabled' },
    { label: 'Budget period updates', field: 'budgetPeriodUpdatesEnabled' },
    { label: 'Budget finalization emails', field: 'budgetFinalizationUpdatesEnabled' },
    { label: 'Generated budget report emails', field: 'generatedReportEmailsEnabled' },
  ] },
  { id: 'financial', title: 'Financial data', summary: 'Transaction processing and transfer matching', description: 'Control how the app processes transactions and matches transfers.', options: [
    { label: 'Internal transfer matching', field: 'internalTransferMatchingEnabled' },
    { label: 'Cross-bank transfer matching', field: 'crossBankTransferMatchingEnabled' },
    { label: 'Unprocessed transactions', field: 'unprocessedTransactionsEnabled' },
  ] },
  { id: 'reports', title: 'Report delivery', summary: 'Budget report schedule and generation', description: 'Choose when budget reports are sent and what they include.', options: [
    { label: 'Scheduled budget report delivery' },
    { label: 'Advanced budget reports', feature: 'AdvancedBudgetReports' },
  ] },
  { id: 'ai', title: 'AI preferences', summary: 'Financial guidance, external research and privacy', description: 'Manage chat features, permissions and what the app remembers.', options: [
    { label: 'Financial guidance', field: 'financialAdvisorEnabled' },
    { label: 'External research', field: 'externalResearchEnabled' },
    { label: 'Financial chat history retention' },
  ] },
  { id: 'security', title: 'Document security', summary: 'Document password and recovery', description: 'Manage the password that protects your financial documents.', options: [
    { label: 'Document password', field: 'isSet' },
  ] },
  { id: 'access', title: 'API access', summary: 'Personal access tokens for integrations', description: 'Manage tokens that give integrations access to your budgets.', options: [{ label: 'Personal access tokens' }] },
];

const sessionSettingsDirectoryEntry: SettingDirectoryEntry & { description: string } = {
  id: 'session', title: 'App timeout', summary: 'Inactivity and automatic sign-out',
  description: 'Choose when inactivity signs you out of this phone.',
  options: [{ label: 'Inactivity timeout' }],
};

export function settingsDirectory(query: string, features: ReadonlySet<string>) {
  const terms = query.toLowerCase().trim().split(/\s+/).filter(Boolean);
  const matches = (value: string) => terms.every((term) => value.toLowerCase().includes(term));
  return [sessionSettingsDirectoryEntry, ...sections].flatMap((section) => {
    const options = section.options.filter((option) => !option.feature || features.has(option.feature));
    const matched = matches(section.title + ' ' + section.summary) ? options : options.filter(({ label }) => matches(section.title + ' ' + label));
    return matched.length ? [{ ...section, options: matched }] : [];
  });
}
