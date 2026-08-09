import { ReactNode } from 'react';
import { Pressable, ScrollView, StatusBar, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { ThemeMode } from '../../../../theme/ThemeMode';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';

interface AuthScreenLayoutProps {
  colors: AppColors;
  styles: AuthStyles;
  themeMode: ThemeMode;
  onBack?: () => void;
  headerRight?: ReactNode;
  showHeader?: boolean;
  children: ReactNode;
  footer?: ReactNode;
}

export function AuthScreenLayout({
  colors,
  styles,
  themeMode,
  onBack,
  headerRight,
  showHeader = true,
  children,
  footer,
}: AuthScreenLayoutProps) {
  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <View style={styles.screen}>
        <ScrollView
          contentContainerStyle={styles.scrollContent}
          keyboardShouldPersistTaps="handled"
          showsVerticalScrollIndicator={false}
        >
          {showHeader ? (
            <View style={styles.header}>
              <View style={styles.headerSide}>
                {onBack ? (
                  <Pressable
                    accessibilityLabel="Go back"
                    accessibilityRole="button"
                    onPress={onBack}
                    style={styles.headerButton}
                  >
                    <Text style={styles.headerButtonText}>{'<'}</Text>
                  </Pressable>
                ) : null}
              </View>
              <View style={styles.headerSide}>{headerRight ?? null}</View>
            </View>
          ) : null}
          <View style={styles.body}>{children}</View>
          {footer ? <View style={styles.footer}>{footer}</View> : null}
        </ScrollView>
      </View>
    </SafeAreaView>
  );
}
