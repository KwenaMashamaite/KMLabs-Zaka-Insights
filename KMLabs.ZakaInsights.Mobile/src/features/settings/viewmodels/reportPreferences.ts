import type { PreferenceField, SettingsEditorDefinition } from '../models/SettingsEditorDefinition';

const periods = [
  { value: 0, label: 'Previous month', aliases: ['PreviousMonth'] },
  { value: 1, label: '3 months', aliases: ['ThreeMonths'] },
  { value: 2, label: '6 months', aliases: ['SixMonths'] },
];

export const reportGenerationPreferences: SettingsEditorDefinition = {
  title: 'Budget report options', description: 'Choose which periods and data future reports cover.', path: 'financial',
  fields: [
    { key: 'interimBudgetReportsEnabled', label: 'Interim reports', description: 'Allow a report for an active budget.', kind: 'boolean' },
    { key: 'spendingAnalysisPeriod', label: 'Spending comparison', kind: 'choice', choices: periods },
    { key: 'savingsContributionPeriod', label: 'Savings account health', kind: 'choice', choices: periods },
  ],
};

export function reportSectionPreferences(advanced: boolean): SettingsEditorDefinition {
  const fields: PreferenceField[] = [
    { key: 'reportContent.includeBudgets', label: 'Budgets', description: 'Required on all budget reports.', kind: 'boolean', readOnly: true },
    { key: 'reportContent.includeIncomeBreakdown', label: 'Income breakdown', kind: 'boolean' },
    { key: 'reportContent.includeTransactionsBreakdown', label: 'Transactions breakdown', kind: 'boolean' },
    { key: 'reportContent.includeSavingsBreakdown', label: 'Savings breakdown', kind: 'boolean' },
    { key: 'reportContent.includeBenefits', label: 'Benefits', kind: 'boolean' },
    { key: 'reportContent.includeAiInsights', label: 'AI insights', description: advanced ? undefined : 'Advanced reports are unavailable.', kind: 'boolean', readOnly: !advanced },
  ];
  return { title: 'Included report sections', description: 'Choose which topics your budget reports cover.', path: 'financial', fields };
}
