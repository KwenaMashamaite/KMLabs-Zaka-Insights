import { AppArtwork } from './AppArtwork';

export type BottomTabIconName = 'home' | 'transactions' | 'budgets' | 'chat' | 'more';

export function BottomTabIcon({ name, size }: { name: BottomTabIconName; size: number }) {
  return <AppArtwork name={name} size={size + 4} />;
}
