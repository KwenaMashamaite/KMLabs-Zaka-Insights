import { ReactElement, ReactNode } from 'react';
import {
  KeyboardAvoidingView,
  Platform,
  RefreshControlProps,
  ScrollView,
  StatusBar,
  StyleProp,
  StyleSheet,
  View,
  ViewStyle,
} from 'react-native';
import { Edge, SafeAreaView } from 'react-native-safe-area-context';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing } from '../../theme/layoutTokens';
import { ScreenBackdrop, ScreenBackdropMode } from './ScreenBackdrop';

interface ScreenProps {
  children: ReactNode;
  header?: ReactNode;
  footer?: ReactNode;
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
  backdrop = 'subtle',
  edges = ['top', 'right', 'bottom', 'left'],
  scroll = true,
  refreshControl,
  contentStyle,
}: ScreenProps) {
  const { colors, themeMode } = useAppTheme();

  return (
    <View style={[styles.viewport, { backgroundColor: colors.background }]}>
      <ScreenBackdrop mode={backdrop} />
      <StatusBar barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} translucent backgroundColor="transparent" />
      <SafeAreaView edges={edges} style={styles.safeArea}>
        <KeyboardAvoidingView behavior={Platform.OS === 'ios' ? 'padding' : undefined} style={styles.safeArea}>
          {header}
          {scroll ? (
            <ScrollView
              alwaysBounceVertical={refreshControl ? true : undefined}
              contentContainerStyle={[styles.content, refreshControl && styles.fillContent, contentStyle]}
              keyboardShouldPersistTaps="handled"
              overScrollMode={refreshControl ? 'always' : 'auto'}
              refreshControl={refreshControl}
              showsVerticalScrollIndicator={false}
              style={styles.safeArea}
            >
              {children}
            </ScrollView>
          ) : (
            <View style={[styles.safeArea, styles.content, contentStyle]}>{children}</View>
          )}
          {footer ? <View style={[styles.footer, { borderTopColor: colors.softBorder }]}>{footer}</View> : null}
        </KeyboardAvoidingView>
      </SafeAreaView>
    </View>
  );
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
