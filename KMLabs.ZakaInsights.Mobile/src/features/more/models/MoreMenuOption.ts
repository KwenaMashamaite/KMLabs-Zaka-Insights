export type MoreMenuOptionId = 'documents' | 'accounts' | 'uploads' | 'about' | 'salary';

export interface MoreMenuOption {
  id: MoreMenuOptionId;
  label: string;
}
