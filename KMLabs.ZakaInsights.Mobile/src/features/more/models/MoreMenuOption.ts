export type MoreDestinationId = 'salary' | 'uploads' | 'insights' | 'settings' | 'reports';
export type MoreMenuAction = MoreDestinationId | 'signout';
export type MoreMenuOptionId = MoreMenuAction | 'documents' | 'accounts' | 'preferences' | 'profile' | 'about';

export type MoreMenuOption =
  | { id: MoreDestinationId; label: string; kind: 'destination' }
  | { id: 'preferences'; label: string; kind: 'group' }
  | { id: 'signout'; label: string; kind: 'action' }
  | { id: 'documents' | 'accounts' | 'profile' | 'about'; label: string; kind: 'unavailable' };
