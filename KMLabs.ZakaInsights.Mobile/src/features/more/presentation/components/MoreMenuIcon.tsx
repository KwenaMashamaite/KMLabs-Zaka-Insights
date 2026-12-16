import { AppArtwork } from '../../../../shared/components/AppArtwork';
import type { MoreMenuOptionId } from '../../models/MoreMenuOption';

export function MoreMenuIcon({ option, size = 26 }: { option: MoreMenuOptionId; size?: number }) {
  return <AppArtwork name={option} size={size} />;
}
