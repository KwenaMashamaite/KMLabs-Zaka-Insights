export const featureGuides = {
  chat: { title: 'Financial chat', intro: 'Ask about the financial records you’ve imported.', sections: [
    ['Ask a question', 'Use the chat to understand your transactions, budgets and other available records.'],
    ['AI preferences', 'Manage optional financial guidance and public-source research in Settings.'],
  ] },
  insights: { title: 'Overview', intro: 'See how money moves through your imported accounts.', sections: [
    ['Cash flow overview', 'Review money in, money out and fees for the selected period.'],
    ['Category and account breakdowns', 'Apply filters to focus on a set of accounts, dates or transaction categories.'],
  ] },
  transactions: { title: 'Transactions', intro: 'Review money moving through your imported accounts.', sections: [
    ['Transaction ledger', 'Search, filter and open records to see their details.'],
    ['Transaction categories', 'Manage your categories and transaction classifications.'],
    ['Automatic rules', 'Use your transaction rules to classify matching activity.'],
    ['Corrections and splits', 'Open an eligible record to correct how it’s shown or split it across categories.'],
  ] },
  budgets: { title: 'Budgets', intro: 'Plan where each rand will go.', sections: [
    ['Income allocation', 'Allocate available income and review unallocated funds in a budget period.'],
    ['Matching and recurrence', 'Manage budget items and rules for matching imported spending.'],
    ['Budget performance', 'See how actual spending compares with your plan.'],
  ] },
  salary: { title: 'Salary', intro: 'Review imported payslips and employer benefits.', sections: [
    ['Payslip history', 'Browse imported payslips, salary trends and applicable pay breakdowns.'],
    ['Benefits', 'Review imported petrol-card information from the Salary workspace.'],
  ] },
  savings: { title: 'Savings', intro: 'See your eligible savings accounts and goals.', sections: [
    ['Savings workspace', 'Choose an eligible account and review its balance information.'],
    ['Goals and contributions', 'Manage savings goals and view supported contribution history.'],
  ] },
  reports: { title: 'Reports', intro: 'Review available budget reports.', sections: [
    ['Budget reports', 'Open report snapshots and browse past budget reporting periods.'],
    ['Report options', 'Manage generation and delivery preferences in Settings.'],
  ] },
  accounts: { title: 'Accounts', intro: 'Review accounts from imported statements.', sections: [
    ['Account portfolio', 'Filter by bank or account type; open an exact account to inspect or rename it.'],
    ['Credit utilisation', 'Review eligible imported credit usage and supported targets.'],
  ] },
  documents: { title: 'Documents', intro: 'Find available files in your protected document library.', sections: [
    ['Document library', 'Browse saved budgets, payslips and statements when available.'],
    ['Document password', 'Use your document password to unlock protected documents.'],
  ] },
  uploads: { title: 'Uploads', intro: 'Bring in supported statements and payslips.', sections: [
    ['Choose a document type', 'Select a supported bank, payroll or benefits import before choosing your file.'],
    ['Import results', 'Review the result for each file and correct any reported problems.'],
  ] },
  settings: { title: 'Settings', intro: 'Make ZakaInsights work the way you want.', sections: [
    ['Transfer matching', 'Control how eligible transfers are matched without changing the originals.'],
    ['Reminders and delivery', 'Manage optional emails and applicable schedules.'],
    ['Document security', 'Check whether your document password has been set.'],
  ] },
  loans: { title: 'Loans & credit', intro: 'See supported balances from imported statements.', sections: [
    ['Debt overview', 'See total reported debt and each supported category’s share.'],
    ['Car finance', 'Car finance balances aren’t available in the app.'],
  ] },
} as const;

export type FeatureGuideId = keyof typeof featureGuides;
export const primaryGuides: FeatureGuideId[] = ['chat', 'insights', 'transactions', 'budgets', 'salary', 'savings'];
export const secondaryGuides: FeatureGuideId[] = ['reports', 'accounts', 'documents', 'uploads', 'settings', 'loans'];
