export const homeEmptyPanels = {
  balance: {
    label: 'Total balance',
    title: 'No balance yet',
    description: 'Import a bank statement to get started.',
    icon: 'wallet',
  },
  cashFlow: {
    label: 'Cash flow',
    title: 'No cash flow data yet',
    description: 'See money in and out after importing a statement.',
    icon: 'chart',
  },
  recentActivity: {
    label: 'Recent activity',
    title: 'No recent transactions',
    description: 'Imported transactions will appear here.',
    icon: 'receipt',
  },
} as const;
