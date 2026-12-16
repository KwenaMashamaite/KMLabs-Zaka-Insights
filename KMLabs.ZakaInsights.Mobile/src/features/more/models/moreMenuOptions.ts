import type { MoreMenuOption } from './MoreMenuOption';

export const moreWorkspaceOptions: MoreMenuOption[] = [
  { id: 'salary', label: 'Salary', description: 'Payslips, pay history and benefits', kind: 'destination' },
  { id: 'uploads', label: 'Uploads', description: 'Import statements, transactions, payslips and benefits', kind: 'destination' },
  { id: 'insights', label: 'Insights', description: 'Explore cash flow and spending trends', kind: 'destination' },
  { id: 'savings', label: 'Savings', description: 'Balances, goals and contributions', kind: 'destination' },
  { id: 'reports', label: 'Reports', description: 'Review budget snapshots and history', kind: 'destination' },
  { id: 'documents', label: 'Documents', description: 'Find and share saved documents', kind: 'destination' },
  { id: 'accounts', label: 'Accounts', description: 'Review balances and statement history', kind: 'destination' },
  { id: 'loans', label: 'Loans & credit', description: 'Review loans, credit cards and balances', kind: 'destination' },
  { id: 'preferences', label: 'Preferences & app', description: 'Profile, settings, app guide and sign-out', kind: 'group' },
];

export const morePreferencesOptions: MoreMenuOption[] = [
  { id: 'profile', label: 'Profile', description: 'Manage your personal details', kind: 'destination' },
  { id: 'settings', label: 'Settings', description: 'Configure preferences, security and chat', kind: 'destination' },
  { id: 'about', label: 'About', description: 'Explore the app guide and version details', kind: 'destination' },
  { id: 'signout', label: 'Sign out', description: 'End this session and return to sign-in', kind: 'action' },
];
