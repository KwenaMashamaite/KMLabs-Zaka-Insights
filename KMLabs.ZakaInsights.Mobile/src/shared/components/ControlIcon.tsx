import { Icon, type IconName } from 'kmlabs.components.reactnative';
import { View } from 'react-native';
import Svg, { Path } from 'react-native-svg';
import { AppArtwork, type AppArtworkName } from './AppArtwork';

const aliases = {
  "search": "search",
  "filter": "filter",
  "sort": "list",
  "chevron-down": "chevronDown",
  "check": "check",
  "check-circle": "checkCircle",
  "close": "close",
  "trash": "trash",
  "split": "split",
  "history": "history",
  "edit": "edit",
  "undo": "undo",
  "category": "tag",
  "info": "info",
  "alert": "alert",
  "error-circle": "errorCircle",
  "refresh": "refresh",
  "inbox": "inbox",
  "mail": "mail",
  "lock": "lock",
  "upload": "upload",
  "download": "arrowUp",
  "budgets": "budgets",
  "chevron-right": "chevronRight",
  "wallet": "wallet",
  "chart": "barChart",
  "receipt": "receipt",
  "bank": "bank",
  "plus": "plus",
  "paperclip": "paperclip",
  "arrow-up": "arrowUp",
  "stop": "stop",
  "chat": "chat",
  "microphone": "microphone",
  "calendar": "calendar",
  "wifi-off": "wifiOff",
  "cloud-off": "cloudOff"
} as const satisfies Record<string, IconName>;
export type ControlIconName = keyof typeof aliases;

// Direction, selection, status and close controls retain the shared glyphs.
const illustrations: Partial<Record<ControlIconName, AppArtworkName>> = {
  search: 'search', filter: 'filter', sort: 'sort', split: 'split', history: 'history', edit: 'edit',
  category: 'category', refresh: 'refresh', inbox: 'inbox', mail: 'mail', lock: 'lock',
  upload: 'uploads', budgets: 'budgets', wallet: 'wallet', chart: 'chart', receipt: 'receipt',
  bank: 'accounts', chat: 'chat', microphone: 'microphone', calendar: 'calendar',
};

export function ControlIcon({ name, color, size = 20 }: { name: ControlIconName; color: string; size?: number }) {
  if (name === 'download') return <Svg accessible={false} importantForAccessibility="no" width={size} height={size} viewBox="0 0 24 24">
    <Path d="M12 3v12m-4-4 4 4 4-4M5 16v4h14v-4" fill="none" stroke={color} strokeWidth={1.8} strokeLinecap="round" strokeLinejoin="round" />
  </Svg>;
  const illustration = illustrations[name];
  if (illustration) return <AppArtwork name={illustration} size={size} />;
  return <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
    <Icon name={aliases[name]} color={color} size={size} strokeWidth={1.8} />
  </View>;
}
