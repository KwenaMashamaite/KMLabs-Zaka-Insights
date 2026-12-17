import { chatContextPreferences } from './chatContextPreferences';
import { chatRetentionPreferences } from './chatRetention';
import { reportGenerationPreferences, reportSectionPreferences } from './reportPreferences';
import { aiPreferenceRequest } from './aiPreferenceRequest';
import { emailPreferences } from './emailPreferences';
import { budgetDeliveryRequest, payslipScheduleRequest } from './schedulePreferences';
import type { SettingsEditorDefinition } from '../models/SettingsEditorDefinition';

export const settingsEditors = {
  email: emailPreferences,
  chatContext: chatContextPreferences,
  chatWriteDecisions: {
    title: 'Manual approval decision style',
    description: 'Review proposed changes individually or as a group',
    path: 'ai/write-decisions',
    notice: ['Bulk approves all changes you reviewed.', 'Operations still succeed or fail separately.'],
    locked: (values) => values.manualApprovalEnabled !== true ? 'Switch to Manual approval to change this saved preference.' : undefined,
    fields: [{ key: 'mode', label: 'Decision style', kind: 'choice',
      choices: [{ value: 'individual', label: 'Individual' }, { value: 'bulk', label: 'Bulk' }] }],
    toRequest: (values) => ({ mode: values.mode }),
  },
  chatPublicWebSearch: {
    title: 'Public web search', description: 'Search public information from Financial Chat',
    path: 'ai/public-web-search',
    notice: ['Off by default and separate from financial research.', 'When enabled, type /web followed by a public question.', 'Leave out personal information and attachments.'],
    fields: [{ key: 'enabled', label: 'Enable public web search', kind: 'boolean' }],
    toRequest: (values) => ({ enabled: values.enabled === true }),
  },
  chatWriteApproval: {
    title: 'Financial Chat write approval',
    description: 'Choose how eligible proposed changes are approved',
    path: 'ai/write-approval',
    notice: ['Manual is the default.', 'Deletions and other consequential operations always require an explicit decision.'],
    fields: [{ key: 'mode', label: 'Write approval', kind: 'choice',
      choices: [{ value: 'manual', label: 'Manual approval' }, { value: 'auto', label: 'Auto approve eligible actions' }] }],
    toRequest: (values) => ({ mode: values.mode }),
  },
  chatFollowUp: {
    title: 'Follow-ups during a response', description: 'Choose what happens when you send another message',
    path: 'ai/follow-up',
    notice: ['Queue runs follow-ups in order.', 'Send immediately stops the active response before the new one starts.', 'Stopping does not undo changes that already happened.'],
    fields: [{ key: 'mode', label: 'Follow-up behavior', kind: 'choice',
      choices: [{ value: 'queue', label: 'Queue' }, { value: 'immediate', label: 'Send immediately' }] }],
    toRequest: (values) => ({ mode: values.mode }),
  },
  chatOpening: {
    title: 'When Financial chat opens', description: 'Start a new conversation or reopen the most recent saved chat',
    path: 'ai/opening',
    notice: ['Reopening the last chat requires retained history.', 'If no saved chat can be opened, a new chat opens instead.'],
    stateNotice: (values) => values.mode === 'default' ? 'Using this app’s existing opening behavior.' :
      values.mode === 'last' && values.persistentHistoryEnabled !== true ? 'Effective behavior: New chat while history is unavailable.' :
      values.mode === 'last' ? 'Effective behavior: My last chat.' : 'Effective behavior: New chat.',
    fields: [{ key: 'mode', label: 'When chat opens', kind: 'choice',
      choices: [{ value: 'new', label: 'New chat' }, { value: 'last', label: 'My last chat' }] }],
    toRequest: (values) => ({ mode: values.mode }),
  },
  chatDictation: {
    title: 'After voice input', description: 'Choose what happens when Financial Chat finishes transcribing',
    path: 'ai/dictation',
    notice: ['If your message already has text, or the composer changes, the transcript stays in the draft for review.'],
    locked: (values) => values.enabled !== true ? 'Dictation is unavailable under the current app settings.' : undefined,
    fields: [{ key: 'mode', label: 'After voice input', kind: 'choice',
      choices: [{ value: 'review', label: 'Review before sending' }, { value: 'send', label: 'Automatically send' }] }],
    toRequest: (values) => ({ mode: values.mode }),
  },
  payslipSchedule: {
    title: 'Payslip reminders', description: 'Schedule payslip and budget setup reminders', path: 'payslip-upload-reminders',
    notice: ['Turning off reminders clears their custom schedule.', 'Other email preferences are unchanged.'],
    showTimeZone: true,
    fields: [
      { key: 'enabled', label: 'Payslip upload reminders', description: 'Receive email reminders to upload a payslip and set up a budget.', kind: 'boolean' },
      { key: 'dayOfMonth', label: 'Day of the month', kind: 'integer', min: 1, max: 31, visible: (values) => values.enabled === true },
      { key: 'runAt', label: 'Time', kind: 'time', visible: (values) => values.enabled === true },
      { key: 'frequencyDays', label: 'Repeat every (days)', kind: 'integer', min: 1, max: 2147483647, visible: (values) => values.enabled === true },
      { key: 'maxTimes', label: 'Maximum reminders', kind: 'integer', min: 1, max: 2147483647, visible: (values) => values.enabled === true },
    ],
    toRequest: payslipScheduleRequest,
  },
  aiFeatures: {
    title: 'AI features', description: 'Choose what the assistant can do', path: 'ai',
    notice: ['These choices apply to future replies only.', 'They don’t change settings for saved conversations.'],
    fields: [
      { key: 'financialAdvisorEnabled', label: 'Financial guidance', description: 'Allow AI-generated financial guidance.', kind: 'boolean' },
      { key: 'externalResearchEnabled', label: 'Up-to-date information', description: 'Allow searches of public sources when needed.', kind: 'boolean' },
    ],
    toRequest: aiPreferenceRequest,
  },
  reportGeneration: reportGenerationPreferences,
  reportSections: reportSectionPreferences(false),
  budgetDelivery: {
    title: 'Budget report delivery', description: 'Choose when to receive budget reports by email.', path: 'budget-document-delivery',
    notice: ['A custom delivery date must be after the previous budget period closes and before the next period closes.', 'Shorter months use the last calendar day.'],
    showTimeZone: true,
    fields: [
      { key: 'usesDefaultSchedule', label: 'Use default delivery schedule', kind: 'boolean' },
      { key: 'defaultDayOfMonth', label: 'Default delivery day', kind: 'integer', readOnly: true, min: 1, max: 31,
        visible: (values) => values.usesDefaultSchedule === true },
      { key: 'defaultRunAt', label: 'Default delivery time', kind: 'time', readOnly: true,
        visible: (values) => values.usesDefaultSchedule === true },
      { key: 'dayOfMonth', label: 'Day of month', kind: 'choice',
        choices: Array.from({ length: 31 }, (_, i) => ({ value: i + 1, label: 'Day ' + (i + 1) })),
        visible: (values) => values.usesDefaultSchedule === false },
      { key: 'runAt', label: 'Delivery time', kind: 'time', visible: (values) => values.usesDefaultSchedule === false },
    ],
    toRequest: budgetDeliveryRequest,
    savedMessage: (values) => values.currentReportWillBeResent === true
      ? 'Schedule saved. The server has rescheduled the report for the current closed period.'
      : 'Delivery schedule saved.',
  },
  chatRetention: { ...chatRetentionPreferences, toRequest: aiPreferenceRequest },
  transactions: {
    title: 'Transaction preferences', description: 'Choose which transactions to show and how to match transfers.', path: 'financial',
    notice: ['Matching changes how imported transfers are shown.', 'Your personal rules and original transactions are not deleted.'],
    fields: [
      { key: 'unprocessedTransactionsEnabled', label: 'Unprocessed transactions', description: 'Show imported entries with no money-in, money-out or fee amount.', kind: 'boolean' },
      { key: 'internalTransferMatchingEnabled', label: 'Internal transfer matching', description: 'Recognise money moved between your accounts at the same bank.', kind: 'boolean' },
      { key: 'crossBankTransferMatchingEnabled', label: 'Cross-bank transfer matching', description: 'Recognise transfers between accounts at different banks.', kind: 'boolean' },
    ],
  },
} satisfies Record<string, SettingsEditorDefinition>;

export type SettingsEditorId = keyof typeof settingsEditors;
