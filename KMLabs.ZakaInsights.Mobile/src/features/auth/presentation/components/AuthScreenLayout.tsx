import { StatusBar } from 'expo-status-bar';
import { ReactNode } from 'react';
import { Pressable, SafeAreaView, ScrollView, Text, View } from 'react-native';
import { ThemeMode } from '../../../../theme/ThemeMode';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';
import { LogoMark } from './LogoMark';
import { ThemeToggle } from './ThemeToggle';

interface AuthScreenLayoutProps {
  colors: AppColors;
  styles: AuthStyles;
  themeMode: ThemeMode;
  onToggleTheme: () => void;
  onBack?: () => void;
  children: ReactNode;
  footer?: ReactNode;
}

export function AuthScreenLayout({ colors, styles, themeMode, onToggleTheme, onBack, children, footer }: AuthScreenLayoutProps) {
  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar style={themeMode === 'dark' ? 'light' : 'dark'} />
      <View style={styles.screen}>
        <ScrollView contentContainerStyle={styles.scrollContent} keyboardShouldPersistTaps="handled" showsVerticalScrollIndicator={false}>
          <View style={styles.header}>
            <View style={styles.headerSide}>
              {onBack ? (
                <Pressable accessibilityLabel="Go back" accessibilityRole="button" onPress={onBack} style={styles.headerButton}>
                  <Text style={styles.headerButtonText}>‹</Text>
                </Pressable>
              ) : null}
            </View>
            <LogoMark colors={colors} styles={styles} />
            <View style={styles.headerSide}>
              <ThemeToggle colors={colors} styles={styles} themeMode={themeMode} onPress={onToggleTheme} />
            </View>
          </View>
          <View style={styles.body}>{children}</View>
          {footer ? <View style={styles.footer}>{footer}</View> : null}
        </ScrollView>
      </View>
    </SafeAreaView>
  );
}
