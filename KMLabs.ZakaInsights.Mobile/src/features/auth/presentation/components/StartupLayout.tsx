import { ReactNode } from 'react';
import { StatusBar, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AppColors } from '../../../../theme/appTheme';
import { ThemeMode } from '../../../../theme/ThemeMode';

interface StartupLayoutProps {
  colors: AppColors;
  themeMode: ThemeMode;
  children: ReactNode;
  backdrop?: ReactNode;
}

export function StartupLayout({ colors, themeMode, children, backdrop }: StartupLayoutProps) {
  return (
    <View style={[styles.viewport, { backgroundColor: colors.background }]}>
      {backdrop}
      <StatusBar backgroundColor="transparent" translucent barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <SafeAreaView style={styles.safeArea}>{children}</SafeAreaView>
    </View>
  );
}

const styles = StyleSheet.create({
  viewport: { flex: 1 },
  safeArea: { flex: 1 },
});
