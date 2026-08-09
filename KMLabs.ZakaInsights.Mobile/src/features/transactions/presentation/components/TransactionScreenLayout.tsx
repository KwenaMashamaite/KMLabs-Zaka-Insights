import { ReactNode } from 'react';
import { Pressable, ScrollView, StatusBar, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { createTransactionStyles } from '../transactionStyles';

interface TransactionScreenLayoutProps {
  children: ReactNode;
  eyebrow?: string;
  title: string;
  subtitle?: string;
  onBack?: () => void;
  headerAction?: { label: string; onPress: () => void };
  scroll?: boolean;
}

export function TransactionScreenLayout({ children, eyebrow, title, subtitle, onBack, headerAction, scroll = true }: TransactionScreenLayoutProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const content = (
    <>
      <View style={styles.header}>
        <View style={styles.headerSide}>
          {onBack ? <Pressable accessibilityLabel="Go back" accessibilityRole="button" onPress={onBack} style={styles.headerButton}><Text style={styles.headerButtonText}>‹</Text></Pressable> : null}
        </View>
        <View style={styles.headerSide}>
          {headerAction ? <Pressable accessibilityRole="button" onPress={headerAction.onPress}><Text style={styles.headerActionText}>{headerAction.label}</Text></Pressable> : null}
        </View>
      </View>
      {eyebrow ? <Text style={styles.eyebrow}>{eyebrow}</Text> : null}
      <Text style={styles.title}>{title}</Text>
      {subtitle ? <Text style={styles.subtitle}>{subtitle}</Text> : null}
      {children}
    </>
  );

  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <View style={styles.screen}>
        {scroll ? <ScrollView contentContainerStyle={styles.scroll} keyboardShouldPersistTaps="handled" showsVerticalScrollIndicator={false}>{content}</ScrollView> : content}
      </View>
    </SafeAreaView>
  );
}
