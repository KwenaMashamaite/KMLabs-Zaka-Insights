import type { MoreMenuOption } from './MoreMenuOption';

export const moreWorkspaceOptions: MoreMenuOption[] = [
  { id: 'salary', label: 'Salary', kind: 'destination' },
  { id: 'uploads', label: 'Uploads', kind: 'destination' },
  { id: 'insights', label: 'Insights', kind: 'destination' },
  { id: 'savings', label: 'Savings', description: 'Balances, goals and contributions', kind: 'destination' },
  { id: 'reports', label: 'Reports', kind: 'destination' },
  { id: 'documents', label: 'Documents', kind: 'destination' },
  { id: 'accounts', label: 'Accounts', kind: 'destination' },
  { id: 'loans', label: 'Loans & credit', kind: 'destination' },
  { id: 'preferences', label: 'Preferences & app', kind: 'group' },
];

export const morePreferencesOptions: MoreMenuOption[] = [
  { id: 'profile', label: 'Profile', kind: 'destination' },
  { id: 'settings', label: 'Settings', kind: 'destination' },
  { id: 'about', label: 'About', kind: 'destination' },
  { id: 'signout', label: 'Sign out', kind: 'action' },
];
