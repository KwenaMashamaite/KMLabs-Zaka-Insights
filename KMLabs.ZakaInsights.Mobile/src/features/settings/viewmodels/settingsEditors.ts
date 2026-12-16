import type { SettingsEditorDefinition } from '../models/SettingsEditorDefinition';

export const settingsEditors = {
  email: {
    title: 'Email preferences', subtitle: 'Choose which optional emails you receive', path: 'notifications',
    notice: 'Account verification, sign-in and password reset emails are essential and are not affected by these preferences.',
    fields: [
      { key: 'paySlipUploadRemindersEnabled', label: 'Payslip and budget reminders', description: 'Reminders to upload a payslip or set up a budget.', kind: 'boolean' },
      { key: 'budgetPeriodUpdatesEnabled', label: 'Budget period updates', description: 'A notification when a new budget period is created.', kind: 'boolean' },
      { key: 'budgetFinalizationUpdatesEnabled', label: 'Budget finalisation updates', description: 'A confirmation email when a budget is finalised.', kind: 'boolean' },
      { key: 'generatedReportEmailsEnabled', label: 'Generated report emails', description: 'Automatic delivery of generated budget reports.', kind: 'boolean' },
    ],
  },
  transactions: {
    title: 'Transaction preferences', subtitle: 'Display and transfer matching', path: 'financial',
    notice: 'Matching changes how imported transfers are shown. Your personal rules and original transactions are not deleted.',
    fields: [
      { key: 'unprocessedTransactionsEnabled', label: 'Unprocessed transactions', description: 'Show transactions that haven’t been processed yet.', kind: 'boolean' },
      { key: 'internalTransferMatchingEnabled', label: 'Internal transfer matching', description: 'Match eligible transfers within one bank.', kind: 'boolean' },
      { key: 'crossBankTransferMatchingEnabled', label: 'Cross-bank transfer matching', description: 'Match eligible transfers across banks.', kind: 'boolean' },
    ],
  },
} satisfies Record<string, SettingsEditorDefinition>;

export type SettingsEditorId = keyof typeof settingsEditors;
