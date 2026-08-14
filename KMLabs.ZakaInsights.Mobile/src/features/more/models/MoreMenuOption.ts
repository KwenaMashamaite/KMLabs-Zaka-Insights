export type MoreMenuOptionId = 'documents' | 'accounts' | 'uploads' | 'about' | 'salary' | 'signout';

export interface MoreMenuOption {
  id: MoreMenuOptionId;
  label: string;
}
