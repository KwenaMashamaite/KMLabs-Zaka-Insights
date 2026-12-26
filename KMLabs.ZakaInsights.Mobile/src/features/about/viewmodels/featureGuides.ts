import { uploadProviders, uploadTypeDetails } from '../../uploads/models/uploadOptions';
import type { UploadMode } from '../../uploads/models/UploadMode';

export type GuideDetailArtwork = 'upload' | 'statement' | 'ledger' | 'payslip' | 'petrol' | 'bank' | 'transfer' |
  'search' | 'tag' | 'history' | 'creditCard' | 'calendar' | 'gear' | 'analysis' | 'shield' | 'savings' | 'goal' |
  'loan' | 'chat' | 'approval' | 'globe' | 'email' | 'appearance' | 'profile' | 'key' | 'delete';

interface FeatureGuide {
  title: string;
  intro: string;
  location: string;
  sections: readonly (readonly [heading: string, copy: string, artwork: GuideDetailArtwork])[];
}

const importArtwork: Record<UploadMode, GuideDetailArtwork> = {
  statements: 'statement', transactions: 'ledger', payslips: 'payslip', benefits: 'petrol', carFinance: 'loan',
};
const uploadModes = Object.keys(importArtwork) as UploadMode[];
const supportedImports = uploadModes.map((mode) => [
  uploadTypeDetails[mode].format,
  uploadProviders[mode].map(({ name }) => name).join(' and ') + '.',
  importArtwork[mode],
] as const);

export const featureGuides = {
  uploads: { title: 'Uploads', intro: 'Bring bank, payroll, petrol-card and car finance records into the app.', location: 'More → Uploads', sections: [
    ['Choose the right import', 'Select the file type and provider before choosing files. Uploads shows which files were imported and which need attention. If a source PDF is protected, supply its password when prompted. This can differ from your ZakaInsights document password.', 'upload'],
    ...supportedImports,
  ] },
  home: { title: 'Home', intro: 'Get a snapshot of your money and jump into common tasks.', location: 'Bottom tab → Home', sections: [
    ['Balances and coverage', 'The balance card shows the latest reported cash balance and the statement date it comes from. Expand earlier balances to see other statement dates; those amounts are not included in the latest total.', 'bank'],
    ['Cash flow and recent activity', 'Review money in and money out for the displayed statement period, check the recent activity list, or use the shortcuts to import a statement and open Budgets, Transactions, Savings or Accounts.', 'transfer'],
  ] },
  transactions: { title: 'Transactions', intro: 'Find, understand and organise individual transactions.', location: 'Bottom tab → Transactions', sections: [
    ['Find and compare transactions', 'Search descriptions, then narrow the ledger by period, account or other filters. Open a row for its amounts, date and account. Use Summary for totals, graphs and the underlying chart values.', 'search'],
    ['Names, descriptions and categories', 'Change how an eligible transaction is labelled or categorised. Category breakdowns take you back to the matching records. Under Categories, browse bank categories and create custom categories to use across all your banks. Choose an optional icon for a bank category without changing the imported record. Use Category groups to organise related transactions with matching rules.', 'tag'],
    ['Splits, overrides and transfers', 'Split an eligible transaction across categories or manage an existing split. Manage Import rules under Categories to replace matching categories on future imports. Use personal transfer rules for repeated transfers. Matching shows transfers between accounts without rewriting the imported banking records.', 'transfer'],
  ] },
  accounts: { title: 'Accounts', intro: 'Explore imported accounts, balances and their statements.', location: 'More → Accounts', sections: [
    ['Account portfolio', 'Filter by bank or account type. Open an account to see its masked number, reported balances, statement date and other details. You can give an account a name that makes sense to you.', 'bank'],
    ['Statement history', 'Open a previous statement, its transactions or the retained PDF when available. Removing an imported statement or account affects the records in ZakaInsights, not your bank account. Read the confirmation before removing data.', 'history'],
    ['Credit utilisation', 'Review how much credit you used for an eligible account or across supported accounts. Open the history to compare the percentage used with the amount used. Set a supported utilisation target from the account view.', 'creditCard'],
  ] },
  budgets: { title: 'Budgets', intro: 'Give your income a plan and track actual spending against it.', location: 'Bottom tab → Budgets', sections: [
    ['Budget periods and allocations', 'Create or select a period, then see what is budgeted and what is still unallocated. Add editable items and distinguish maximum spending limits from minimum targets. Some income or unallocated rows are managed by the app.', 'calendar'],
    ['Rules, components and recurring items', 'Use matching rules to assign imported activity to items. Include or exclude eligible components where available, and use recurring items for spending you want to follow across periods.', 'gear'],
    ['Actuals and breakdowns', 'Open an item to see its transactions, daily spend, movement or breakdown. The Composition filter changes the active chart scope. Recurring history shows comparisons across periods when there’s data.', 'analysis'],
    ['Finalising a period', 'Review all allocations and actuals first. Finalising makes that budget read-only, so items can no longer be added, changed or removed.', 'shield'],
  ] },
  savings: { title: 'Savings', intro: 'Track balances, goals, monthly targets and contributions.', location: 'More → Savings', sections: [
    ['Balances and contribution history', 'Review eligible savings accounts and their reported balances, or filter contributions by account and period. An imported balance tells you what the statement reported, not your live bank balance.', 'savings'],
    ['Goals and monthly targets', 'Create a goal for an eligible account, set a target amount and date, and manage monthly targets. Repeat targets where useful and close an eligible goal once it’s reached.', 'goal'],
    ['Allocate recorded savings', 'Distribute available savings manually, automatically, or to a specific target. Where available, turn on auto-commit for future allocations. Allocating or closing a goal records progress in ZakaInsights; it does not move money.', 'transfer'],
  ] },
  salary: { title: 'Salary', intro: 'Understand payslips, increases and annual pay trends.', location: 'More → Salary', sections: [
    ['Payslips and pay details', 'Browse by period and provider. Open a payslip to review the available gross, net, cost-to-company and bonus amounts and their breakdowns. View or share the original PDF when it’s retained.', 'payslip'],
    ['History, increase and annual views', 'Use History to compare individual pay periods, Increase to compare the earliest and latest eligible payslips for the selected scope, and Annual to review the months imported for a year. A partial year isn’t a full-year total.', 'history'],
    ['Benefits', 'Open Benefits from Salary for imported petrol-card statements and vehicle usage.', 'petrol'],
  ] },
  benefits: { title: 'Petrol-card benefits', intro: 'Review fuel, distance, company limits and employee contributions.', location: 'More → Salary → Benefits', sections: [
    ['Statements and transactions', 'After importing a supported petrol-card statement, open it from Benefits. Browse the statement, sort its transactions, inspect individual fuel entries or vehicle details, and open the original PDF if retained.', 'statement'],
    ['Usage and company limit', 'Compare fuel litres or distance for the selected card or all supported imported cards. Set the company limit where available to see how much of the reported spending falls to you.', 'petrol'],
  ] },
  insights: { title: 'Insights', intro: 'See your net position, cash flow and spending patterns.', location: 'More → Insights', sections: [
    ['Net position and financial status', 'See cash and savings less supported debt, alongside budget, savings and cash-flow status. Missing information is reported as unavailable rather than assumed to be zero.', 'analysis'],
    ['Filters and breakdowns', 'Set the period and account scope to explore money in, money out, fees and categories. Open the relevant breakdown or transaction when you need to see what contributed to a figure.', 'search'],
  ] },
  reports: { title: 'Reports', intro: 'Review budget snapshots, history and budget health.', location: 'More → Reports', sections: [
    ['Budget snapshots and history', 'Compare actual spending with the plan, inspect budget health and open the underlying budgets or items. View past report periods to spot changes over time.', 'history'],
    ['Report creation and delivery', 'Available options depend on your account settings. Set report generation, content and email delivery under Settings. Look in Documents for a saved report that’s available to open, share or email.', 'email'],
  ] },
  documents: { title: 'Documents', intro: 'Find, open and share retained statements, payslips and budget PDFs.', location: 'More → Documents', sections: [
    ['Find a file', 'Search the library for available budget reports, payslips and statements. Not every import has a retained PDF. A missing original may need to be imported again.', 'search'],
    ['Open or share a protected PDF', 'Set a document password in Settings → Document security if prompted. Use it to open or share eligible documents. Supported generated budget reports can also be emailed when the option is available.', 'shield'],
  ] },
  loans: { title: 'Loans & credit', intro: 'Understand supported debt and imported credit-card balances.', location: 'More → Loans & credit', sections: [
    ['Imported loan balances', 'See the total and breakdown from supported imported loan categories.', 'loan'],
    ['Credit cards', 'Open an eligible credit card for amount owed, limit, available credit, utilisation and the statement date.', 'creditCard'],
    ['What’s included', 'Figures reflect the most recent supported imported statements, not live debts or balances from every lender. Import a supported car finance statement to review your agreement, outstanding capital, repayment progress and statement activity.', 'statement'],
  ] },
  chat: { title: 'Chat', intro: 'Ask about your records, with control over what the assistant can access or change.', location: 'Bottom tab → Chat', sections: [
    ['Ask and check the answer', 'Try “What did I spend on groceries last month?” Ask about your imported records, attach supported images or dictate when available. Open included record links and check the underlying figures before relying on an answer.', 'chat'],
    ['Tool permissions', 'Use Settings → AI to choose which supported records and actions Chat may access. Unavailable features or actions outside the access you grant are not unlocked by asking in chat.', 'shield'],
    ['Review proposed changes', 'Manual approval is the default. Review the action and the record before confirming or rejecting it. Consequential actions still require a decision even when eligible automatic approval is enabled.', 'approval'],
    ['History, voice and follow-ups', 'Choose whether to keep history, how much prior conversation the assistant uses, and whether to reopen your last saved chat. With history on, you can manage saved chats or clear a date range. Choose whether voice input stays as a draft or sends when eligible, and whether follow-ups queue or interrupt a reply.', 'history'],
    ['Public information and financial guidance', 'Optional AI features are controlled in Settings. To search the public web directly, enable Public web search and start a public question with /web. Don’t include private details or attachments in those requests. AI answers can be wrong and aren’t professional financial advice.', 'globe'],
  ] },
  settings: { title: 'Settings', intro: 'Choose your preferences, security, assistant controls and delivery options.', location: 'More → Preferences & app → Settings', sections: [
    ['Appearance and financial data', 'Follow the device theme or pick Light or Dark. Use financial settings to control transaction display and eligible internal or cross-bank matching. Search Settings to find an individual option.', 'appearance'],
    ['Reminders and reports', 'Manage email preferences, payslip and budget reminders, report options and budget report delivery schedules, where available.', 'email'],
    ['App timeout', 'Choose when inactivity signs you out on this phone. The default is two minutes. A longer timeout lets the app renew your session while you’re active.', 'history'],
    ['Security and integrations', 'Set your document password separately from sign-in. Personal access tokens give eligible integrations account access. Keep them private and revoke tokens you no longer use.', 'shield'],
    ['AI preferences', 'Control access and actions, approval style, context, history, public search, dictation and follow-up behaviour. Availability depends on the account and feature settings.', 'chat'],
  ] },
  profile: { title: 'Profile & sign-in', intro: 'Manage your personal details and how you access your account.', location: 'More → Preferences & app → Profile', sections: [
    ['Profile details and sign-out', 'View your sign-in email and update your name. To leave the app without deleting your account, choose Sign out in More.', 'profile'],
    ['Verification and biometrics', 'Follow the email verification step when prompted. Use Forgot password on the sign-in screen to recover access. If your device supports biometrics, opt in on the regular sign-in screen to use it on future sign-ins.', 'key'],
    ['Delete your account', 'Deleting your account is different from signing out or removing a statement. Review the consequences shown on the confirmation before continuing.', 'delete'],
  ] },
} satisfies Record<string, FeatureGuide>;

export type FeatureGuideId = keyof typeof featureGuides;

export const guideGroups = [
  { title: 'Bring in and explore your data', ids: ['uploads', 'home', 'transactions', 'accounts', 'insights'] },
  { title: 'Plan and track your money', ids: ['budgets', 'savings', 'salary', 'benefits', 'loans'] },
  { title: 'Get answers and manage your account', ids: ['chat', 'reports', 'documents', 'settings', 'profile'] },
] as const satisfies readonly { title: string; ids: readonly FeatureGuideId[] }[];

function normalise(value: string) {
  return value.toLowerCase().normalize('NFKD').replace(/\p{M}/gu, '').replace(/[^\p{L}\p{N}]+/gu, ' ').trim();
}

export function searchFeatureGuides(query: string): FeatureGuideId[] {
  const terms = normalise(query).split(' ').filter(Boolean);
  return guideGroups.flatMap(({ ids }) => [...ids]).filter((id) => {
    const { title, intro, location, sections } = featureGuides[id];
    const text = normalise([title, intro, location, ...sections.flatMap(([heading, copy]) => [heading, copy])].join(' '));
    return terms.every((term) => text.includes(term));
  });
}
