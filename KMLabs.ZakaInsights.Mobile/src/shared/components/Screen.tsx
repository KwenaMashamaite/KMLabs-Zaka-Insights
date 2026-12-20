import { ReactElement, ReactNode } from 'react';
import {
  Platform,
  RefreshControlProps,
  StatusBar,
  StyleProp,
  StyleSheet,
  View,
  ViewStyle,
} from 'react-native';
import { type Edge } from 'react-native-safe-area-context';
import { ScreenFrame } from 'kmlabs.components.reactnative';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing } from '../../theme/layoutTokens';
import { ScreenBackdrop, ScreenBackdropMode } from './ScreenBackdrop';

interface ScreenProps {
  children: ReactNode;
  header?: ReactNode;
  footer?: ReactNode;
  overlay?: ReactNode;
  backdrop?: ScreenBackdropMode;
  edges?: Edge[];
  scroll?: boolean;
  refreshControl?: ReactElement<RefreshControlProps>;
  contentStyle?: StyleProp<ViewStyle>;
}

export function Screen({
  children,
  header,
  footer,
  overlay,
  backdrop = 'subtle',
  edges = ['top', 'right', 'bottom', 'left'],
  scroll = true,
  refreshControl,
  contentStyle,
}: ScreenProps) {
  const { colors, themeMode } = useAppTheme();

  const frame = (
    <ScreenFrame
      edges={edges}
      viewportStyle={styles.viewport}
      backdrop={<ScreenBackdrop mode={backdrop} />}
      chrome={<StatusBar barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} translucent backgroundColor="transparent" />}
      fixedHeader={header}
      footer={footer ? <View style={[styles.footer, { borderTopColor: colors.softBorder }]}>{footer}</View> : undefined}
      keyboardBehavior={Platform.OS === 'ios' ? 'padding' : undefined}
      scroll={scroll}
      refreshControl={refreshControl}
      scrollProps={{ alwaysBounceVertical: refreshControl ? true : undefined, overScrollMode: refreshControl ? 'always' : 'auto',
        showsVerticalScrollIndicator: false, style: styles.safeArea }}
      scrollStyle={[styles.content, refreshControl && styles.fillContent, contentStyle]}
      fixedStyle={[styles.safeArea, styles.content, contentStyle]}
    >
      {children}
    </ScreenFrame>
  );

  return overlay !== undefined ? <View style={styles.viewport}>{frame}{overlay}</View> : frame;
}

const styles = StyleSheet.create({
  viewport: { flex: 1, overflow: 'hidden' },
  safeArea: { flex: 1 },
  content: { paddingHorizontal: spacing.screen, paddingBottom: spacing.xxl },
  fillContent: { flexGrow: 1 },
  footer: {
    borderTopWidth: StyleSheet.hairlineWidth,
    paddingHorizontal: spacing.screen,
    paddingVertical: spacing.sm,
  },
});
