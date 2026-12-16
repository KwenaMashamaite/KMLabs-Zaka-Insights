export type MoreDestinationId = 'salary' | 'uploads' | 'insights' | 'settings' | 'reports' | 'accounts' | 'loans' | 'profile' | 'documents' | 'savings' | 'about';
export type MoreMenuAction = MoreDestinationId | 'signout';
export type MoreMenuOptionId = MoreMenuAction | 'preferences';

export type MoreMenuOption =
  | { id: MoreDestinationId; label: string; description?: string; kind: 'destination' }
  | { id: 'preferences'; label: string; kind: 'group' }
  | { id: 'signout'; label: string; kind: 'action' }
  | { id: MoreMenuOptionId; label: string; kind: 'unavailable' };
