export type MoreDestinationId = 'salary' | 'uploads' | 'insights';
export type MoreMenuAction = MoreDestinationId | 'signout';
export type MoreMenuOptionId = MoreMenuAction | 'documents' | 'accounts' | 'preferences' | 'profile' | 'settings' | 'about';

export type MoreMenuOption =
  | { id: MoreDestinationId; label: string; kind: 'destination' }
  | { id: 'preferences'; label: string; kind: 'group' }
  | { id: 'signout'; label: string; kind: 'action' }
  | { id: 'documents' | 'accounts' | 'profile' | 'settings' | 'about'; label: string; kind: 'unavailable' };
