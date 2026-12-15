import type { SettingsSectionId } from '../models/SettingsSectionId';

interface SettingDirectoryEntry {
  id: SettingsSectionId;
  title: string;
  summary: string;
  options: { label: string; field?: string; feature?: string }[];
}

const sections: SettingDirectoryEntry[] = [
  { id: 'appearance', title: 'Appearance', summary: 'App theme and system appearance', options: [{ label: 'System theme' }] },
  { id: 'notifications', title: 'Notifications', summary: 'Optional email and reminders', options: [
    { label: 'Payslip upload reminders', field: 'paySlipUploadRemindersEnabled' },
    { label: 'Budget period updates', field: 'budgetPeriodUpdatesEnabled' },
    { label: 'Budget finalization emails', field: 'budgetFinalizationUpdatesEnabled' },
    { label: 'Generated budget report emails', field: 'generatedReportEmailsEnabled' },
  ] },
  { id: 'financial', title: 'Financial data', summary: 'Transaction processing and transfer matching', options: [
    { label: 'Internal transfer matching', field: 'internalTransferMatchingEnabled' },
    { label: 'Cross-bank transfer matching', field: 'crossBankTransferMatchingEnabled' },
    { label: 'Unprocessed transactions', field: 'unprocessedTransactionsEnabled' },
  ] },
  { id: 'reports', title: 'Report delivery', summary: 'Budget report schedule and generation', options: [
    { label: 'Scheduled budget report delivery' },
    { label: 'Advanced budget reports', feature: 'AdvancedBudgetReports' },
  ] },
  { id: 'ai', title: 'AI preferences', summary: 'Financial guidance, external research and privacy', options: [
    { label: 'Financial guidance', field: 'financialAdvisorEnabled' },
    { label: 'External research', field: 'externalResearchEnabled' },
    { label: 'Financial chat history retention', feature: 'PersistentChatHistory' },
  ] },
  { id: 'security', title: 'Document security', summary: 'Document password and recovery', options: [
    { label: 'Document password', field: 'isSet' },
  ] },
  { id: 'access', title: 'API access', summary: 'Personal access tokens for integrations', options: [{ label: 'Personal access tokens' }] },
];

export function settingsDirectory(query: string, features: ReadonlySet<string>) {
  const terms = query.toLowerCase().trim().split(/\s+/).filter(Boolean);
  const matches = (value: string) => terms.every((term) => value.toLowerCase().includes(term));
  return sections.flatMap((section) => {
    const options = section.options.filter((option) => !option.feature || features.has(option.feature));
    const matched = matches(section.title + ' ' + section.summary) ? options : options.filter(({ label }) => matches(section.title + ' ' + label));
    return matched.length ? [{ ...section, options: matched }] : [];
  });
}
