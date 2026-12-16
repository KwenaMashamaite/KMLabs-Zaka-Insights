export type MoreDestinationId = 'salary' | 'uploads' | 'insights' | 'settings' | 'reports' | 'accounts' | 'loans' | 'profile' | 'documents' | 'savings' | 'about';
export type MoreMenuAction = MoreDestinationId | 'signout';
export type MoreMenuOptionId = MoreMenuAction | 'preferences';

export type MoreMenuOption = { label: string; description: string } & (
  | { id: MoreDestinationId; kind: 'destination' }
  | { id: 'preferences'; kind: 'group' }
  | { id: 'signout'; kind: 'action' }
  | { id: MoreMenuOptionId; kind: 'unavailable' }
);
