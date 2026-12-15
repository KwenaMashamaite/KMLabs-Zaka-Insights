export type MoreDestinationId = 'salary' | 'uploads' | 'insights' | 'settings' | 'reports' | 'accounts' | 'profile' | 'documents' | 'chat';
export type MoreMenuAction = MoreDestinationId | 'signout';
export type MoreMenuOptionId = MoreMenuAction | 'preferences' | 'about';

export type MoreMenuOption =
  | { id: MoreDestinationId; label: string; kind: 'destination' }
  | { id: 'preferences'; label: string; kind: 'group' }
  | { id: 'signout'; label: string; kind: 'action' }
  | { id: 'about'; label: string; kind: 'unavailable' };
