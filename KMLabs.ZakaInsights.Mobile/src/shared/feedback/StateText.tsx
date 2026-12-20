import { Text } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { typography } from '../../theme/layoutTokens';

/** Persistent status or metadata that belongs with the content it describes. */
export function StateText({ children, live = false }: { children?: string | null; live?: boolean }) {
  const { colors } = useAppTheme();
  if (!children?.trim()) return null;
  return <Text accessibilityLiveRegion={live ? 'polite' : 'none'} style={[typography.body, { color: colors.muted }]}>{children}</Text>;
}
