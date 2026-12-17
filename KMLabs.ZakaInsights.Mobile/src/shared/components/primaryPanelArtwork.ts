import type { AppArtworkName } from './AppArtwork';

/** Maps stable per-workspace option values to ZakaInsights artwork (subtabs bypass this mapping). */
const artwork: Readonly<Record<string, Readonly<Record<string, AppArtworkName>>>> = {
  'Petrol card views': { transactions: 'transactions', vehicle: 'vehicle', statements: 'documents', usage: 'chart' },
  'Budget item sections': { overview: 'budgets', rules: 'settings', history: 'history' },
  'Budget workspace': { budgets: 'budgets', breakdown: 'chart' },
  'Document type': { budgets: 'reports', payslips: 'salary', statements: 'documents' },
  'Loans views': { overview: 'loans', cards: 'creditCard', car: 'carFinance' },
  'Category view': { bars: 'chart', pie: 'insights', transactions: 'transactions' },
  'Budget report view': { snapshot: 'reports', analysis: 'chart', history: 'history' },
  'Savings workspace': { overview: 'savings', contributions: 'receipt', goals: 'budgets', breakdown: 'chart' },
  'Salary workspace': { payslips: 'receipt', history: 'history', benefits: 'salary' },
  'Transaction views': { ledger: 'transactions', transactions: 'transactions', categories: 'category', overrides: 'edit', transfers: 'split' },
  'Category detail views': { breakdown: 'chart', transactions: 'transactions' },
  'Transaction label source': { custom: 'edit', supplied: 'category' },
  'Grouping category views': { setup: 'settings', transactions: 'transactions', breakdown: 'chart' },
  'Transfer rules': { system: 'settings', personal: 'profile' },
  'Upload type': { statements: 'documents', transactions: 'transactions', payslips: 'receipt', benefits: 'salary' },
};

export function primaryPanelArtwork(group: string, optionValue: string): AppArtworkName | undefined {
  return artwork[group]?.[optionValue];
}
