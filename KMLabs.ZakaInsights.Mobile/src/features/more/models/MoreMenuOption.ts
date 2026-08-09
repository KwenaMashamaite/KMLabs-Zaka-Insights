export type MoreMenuOptionId = 'documents' | 'accounts' | 'uploads' | 'about';

export interface MoreMenuOption {
  id: MoreMenuOptionId;
  label: string;
}
