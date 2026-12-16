import { Icon, type IconName } from 'kmlabs.components.reactnative';
import { View } from 'react-native';

const aliases = {
  "search": "search",
  "filter": "filter",
  "chevron-down": "chevronDown",
  "check": "check",
  "close": "close",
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

export function ControlIcon({ name, color, size = 20 }: { name: ControlIconName; color: string; size?: number }) {
  return <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
    <Icon name={aliases[name]} color={color} size={size} strokeWidth={1.8} />
  </View>;
}
