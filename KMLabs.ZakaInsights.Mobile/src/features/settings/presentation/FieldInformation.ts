import type { InformationDocument } from 'kmlabs.components.reactnative';
import type { PreferenceField, PreferencePath } from '../models/SettingsEditorDefinition';
import { informationNote, paragraphSection, toggleHelp } from './SettingsHelpFormats';

type ToggleExplanation = readonly [intro: string, on: string, off: string];
type ChoiceExplanation = { intro: string; options: Record<string, string>; note?: string };

const transfers = {
  internalTransferMatchingEnabled: toggleHelp('internal transfer matching',
    'Recognises money moving between your accounts at the same bank, rather than new income or spending.',
    'ZakaInsights pairs supported outgoing and incoming entries of the same amount on the same day when the bank’s details identify a transfer.',
    'Built-in same-bank matching stops. Entries not matched by a rule you created may count separately in your totals.',
    [paragraphSection('Example', 'Move R500 from your Capitec everyday account to your Capitec savings account. When both sides match, the R500 is shown as a transfer and excluded from income and spending totals.'),
      informationNote('Your records', 'Import transactions for both accounts so both entries are available. Nothing is moved or deleted, and your own transfer rules still apply.')]),
  crossBankTransferMatchingEnabled: toggleHelp('cross-bank transfer matching',
    'Recognises money moving between accounts at different banks, rather than new income or spending.',
    'The built-in rule looks for a recognised payment from Capitec to Discovery Bank and a Discovery deposit of the same amount within seven days, including the same day.',
    'Built-in cross-bank matching stops. Entries not matched by a rule you created may count separately in your totals.',
    [paragraphSection('Example', 'You send R500 from Capitec to Discovery. When both imported entries match, the R500 is shown as a transfer and excluded from income and spending totals.'),
      informationNote('Other transfers', 'Not every bank or direction is covered by the built-in rule. Your own transfer rules still apply, and the original entries are not deleted.')]),
};

const toggles: Record<string, ToggleExplanation> = {
  'financial:unprocessedTransactionsEnabled': ['Some imported entries have no money-in, money-out or fee amount available.', 'Show those entries in your transaction list.', 'Hide those entries without deleting them.'],
  'financial:interimBudgetReportsEnabled': ['Interim reports show an active budget before the period ends.', 'You can request a report for the active period.', 'You cannot request an interim report for an active period. Closed-period reports are separate.'],
  'notifications:paySlipUploadRemindersEnabled': ['Optional reminders to upload a payslip or create a budget.', 'Receive these reminders by email.', 'These reminder emails are not sent.'],
  'notifications:budgetPeriodUpdatesEnabled': ['An optional email when you create a budget period.', 'Receive a confirmation email when a period is created.', 'You can still create a period, but no creation email is sent.'],
  'notifications:budgetFinalizationUpdatesEnabled': ['An optional email when you finalise a budget.', 'Receive a confirmation when a budget is finalised.', 'You can still finalise budgets, but no confirmation email is sent.'],
  'notifications:generatedReportEmailsEnabled': ['Controls automatic budget report delivery, not manual requests.', 'Receive reports by email according to the configured schedule.', 'Automatic delivery stops. Manually requesting a report is separate.'],
  'payslip-upload-reminders:enabled': ['Schedule reminders to upload a payslip or set up the next budget.', 'Receive reminders on the schedule you set.', 'Reminders stop and their custom schedule is cleared. Other emails are unchanged.'],
  'budget-document-delivery:usesDefaultSchedule': ['Choose whether to use the standard automatic delivery schedule.', 'Use the default day and time shown below.', 'Choose a custom day and time for automatic budget report emails.'],
  'ai/public-web-search:enabled': ['Public web search is separate from financial research.', 'Type /web followed by a public question to search the web.', 'Financial Chat does not run /web searches. The separate financial research setting is unchanged.'],
  'ai:financialAdvisorEnabled': ['Controls whether Financial Chat offers AI-generated financial guidance.', 'Financial Chat can offer guidance when supported by the available information.', 'Financial Chat can still answer supported questions about your records, but does not offer financial guidance.'],
  'ai:externalResearchEnabled': ['Controls research for financial questions, separate from the /web option.', 'Financial Chat may consult public sources when they are relevant.', 'Financial Chat does not consult public sources for financial research. The separate /web setting is unchanged.'],
};

const reportSections: Record<string, string> = {
  'reportContent.includeIncomeBreakdown': 'income sources and totals',
  'reportContent.includeTransactionsBreakdown': 'the breakdown of transactions',
  'reportContent.includeSavingsBreakdown': 'savings balances and contributions',
  'reportContent.includeBenefits': 'the breakdown of recorded benefits',
  'reportContent.includeAiInsights': 'AI insights when advanced reports are available',
};

const periods = {
  '0': 'Use the previous month only.',
  '1': 'Use the previous three months.',
  '2': 'Use the previous six months.',
};

const choices: Record<string, ChoiceExplanation> = {
  'ai/write-decisions:mode': { intro: 'Choose how you review proposed changes.', options: {
    individual: 'Decide on one change at a time.',
    bulk: 'Approve or reject the reviewed changes together.',
  }, note: 'Available with Manual approval. Each operation can still succeed or fail separately.' },
  'ai/write-approval:mode': { intro: 'Choose when Financial Chat needs your approval.', options: {
    manual: 'Review each proposal before it runs. This is the default.',
    auto: 'Eligible permitted actions may proceed without asking.',
  }, note: 'Deletions and other consequential actions still require a decision. Your permissions still apply.' },
  'ai/follow-up:mode': { intro: 'Choose what happens when you send another message during a reply.', options: {
    queue: 'Wait for the current reply, then send follow-ups in order.',
    immediate: 'Ask the current response to stop before starting the new one.',
  }, note: 'Stopping a reply does not undo a change that has already happened.' },
  'ai/opening:mode': { intro: 'Choose which conversation you see when Chat opens.', options: {
    new: 'Start a fresh conversation.',
    last: 'Reopen your latest saved conversation. If none can be opened, start fresh.',
  } },
  'ai/dictation:mode': { intro: 'Choose what happens when your recording becomes text.', options: {
    review: 'Put the transcript in the message box so you can edit it before sending.',
    send: 'Send the transcript when it is ready if the message box was empty and has not changed.',
  }, note: 'Existing text, edits or changes to attachments keep the transcript in the draft for review.' },
  'ai/context:selectedStrategyKey': { intro: 'Control how much conversation history is used to prepare replies.', options: {
    off: 'Do not apply extra context reduction.',
    'sliding-window': 'Keep the newest complete exchanges that fit.',
    'rolling-summary': 'Summarise older exchanges and keep recent turns in full.',
  }, note: 'This does not delete or rewrite your saved conversations.' },
  'ai:chatHistoryRetentionPeriod': { intro: 'Choose how long saved chats are kept after their last activity.', options: {
    '0': 'Keep saved chats until you delete them.',
    '1': 'Keep saved chats for 24 hours.',
    '2': 'Keep saved chats for one week.',
    '3': 'Keep saved chats for one month.',
  }, note: 'A shorter retention period can remove older saved chats.' },
  'financial:spendingAnalysisPeriod': { intro: 'Set the lookback for spending comparisons in future budget reports.', options: periods },
  'financial:savingsContributionPeriod': { intro: 'Set the lookback for savings contributions in future budget reports.', options: periods },
};

const schedule: Record<string, { introduction: string; note?: string }> = {
  'payslip-upload-reminders:dayOfMonth': { introduction: 'The calendar day the first reminder is due in the next salary period.', note: 'If the month is shorter, the last day is used.' },
  'payslip-upload-reminders:runAt': { introduction: 'The time of the first reminder in the schedule time zone shown in Settings.' },
  'payslip-upload-reminders:frequencyDays': { introduction: 'How many days to wait between emails after the first reminder.' },
  'payslip-upload-reminders:maxTimes': { introduction: 'The maximum number of reminders for a budget period. Creating that budget stops the reminders.' },
  'budget-document-delivery:defaultDayOfMonth': { introduction: 'The calendar day used by the default automatic delivery schedule.' },
  'budget-document-delivery:defaultRunAt': { introduction: 'The time used by the default automatic delivery schedule in the displayed time zone.' },
  'budget-document-delivery:dayOfMonth': { introduction: 'Choose the calendar day for automatic report emails, after the previous budget closes and before the next closes.', note: 'If the month is shorter, the last day is used.' },
  'budget-document-delivery:runAt': { introduction: 'The time automatic emails are sent in the displayed schedule time zone. Manual reports are unaffected.' },
};

export function preferenceInformation(path: PreferencePath, field: PreferenceField): InformationDocument | undefined {
  const id = path + ':' + field.key;
  const name = field.label.replace(/^[A-Z](?=[a-z])/, (letter) => letter.toLowerCase());
  if (field.readOnly) {
    const intro = schedule[id]?.introduction ?? field.description;
    return intro ? { title: 'About ' + name, introduction: intro,
      blocks: [informationNote('Availability', 'This value is shown for reference and cannot be changed here.')] } : undefined;
  }
  if (path === 'financial' && field.key === 'internalTransferMatchingEnabled') return transfers.internalTransferMatchingEnabled;
  if (path === 'financial' && field.key === 'crossBankTransferMatchingEnabled') return transfers.crossBankTransferMatchingEnabled;
  const toggle = toggles[id];
  if (toggle) {
    const notes = id === 'notifications:paySlipUploadRemindersEnabled'
      ? [informationNote('Essential emails', 'Security and account verification emails are not affected.')]
      : id === 'ai/public-web-search:enabled'
        ? [informationNote('Your data', 'Leave out personal information and attachments when asking public questions.')] : [];
    return toggleHelp(name, ...toggle, notes);
  }
  const report = reportSections[field.key];
  if (path === 'financial' && report) return toggleHelp(name, 'Choose what future budget reports include.',
    'Include ' + report + '.', 'Leave this section out of future reports.');
  const choice = choices[id];
  if (choice) return {
    title: 'About ' + name, introduction: choice.intro,
    blocks: [
      ...(field.choices ?? []).flatMap(({ value, label }) => {
        const key = String(value).toLowerCase();
        const detail = Object.hasOwn(choice.options, key) ? choice.options[key] : undefined;
        return detail ? [paragraphSection(label, detail)] : [];
      }),
      ...(choice.note ? [informationNote('What to know', choice.note)] : []),
    ],
  };
  const timing = schedule[id];
  if (!timing) return undefined;
  const limits = [
    ...(field.min !== undefined ? ['Minimum: ' + field.min] : []),
    ...(field.max !== undefined && field.max < 2147483647 ? ['Maximum: ' + field.max] : []),
  ];
  return { title: 'About ' + name, introduction: timing.introduction, blocks: [
    ...(limits.length ? [{ type: 'section' as const, title: 'Allowed values', bullets: limits }] : []),
    ...(timing.note ? [informationNote('Shorter months', timing.note)] : []),
  ] };
}
