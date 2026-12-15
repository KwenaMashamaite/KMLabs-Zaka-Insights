import type { MoreMenuOption } from './MoreMenuOption';

export const moreWorkspaceOptions: MoreMenuOption[] = [
  { id: 'salary', label: 'Salary', kind: 'destination' },
  { id: 'uploads', label: 'Uploads', kind: 'destination' },
  { id: 'insights', label: 'Insights', kind: 'destination' },
  { id: 'reports', label: 'Reports', kind: 'destination' },
  { id: 'documents', label: 'Documents', kind: 'unavailable' },
  { id: 'accounts', label: 'Accounts', kind: 'unavailable' },
  { id: 'preferences', label: 'Preferences & app', kind: 'group' },
];

export const morePreferencesOptions: MoreMenuOption[] = [
  { id: 'profile', label: 'Profile', kind: 'unavailable' },
  { id: 'settings', label: 'Settings', kind: 'destination' },
  { id: 'about', label: 'About', kind: 'unavailable' },
  { id: 'signout', label: 'Sign out', kind: 'action' },
];
