import type { SettingsEditorDefinition } from '../models/SettingsEditorDefinition';

export const emailPreferences = {
    title: 'Email preferences', description: 'Choose which optional emails you receive', path: 'notifications',
    notice: ['Account verification, sign-in and password reset emails are essential and are not affected by these preferences.'],
    fields: [
      { key: 'paySlipUploadRemindersEnabled', label: 'Payslip and budget reminders', description: 'Reminders to upload a payslip or set up a budget.', kind: 'boolean' },
      { key: 'budgetPeriodUpdatesEnabled', label: 'Budget period updates', description: 'A notification when a new budget period is created.', kind: 'boolean' },
      { key: 'budgetFinalizationUpdatesEnabled', label: 'Budget finalisation updates', description: 'A confirmation email when a budget is finalised.', kind: 'boolean' },
      { key: 'generatedReportEmailsEnabled', label: 'Generated report emails', description: 'Automatic delivery of generated budget reports.', kind: 'boolean' },
    ],
  } satisfies SettingsEditorDefinition;
