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
  titleAction?: { label: string; onPress: () => void };
  fixedContent?: ReactNode;
  footer?: ReactNode;
  scroll?: boolean;
}

export function TransactionScreenLayout({ children, eyebrow, title, subtitle, onBack, headerAction, titleAction, fixedContent, footer, scroll = true }: TransactionScreenLayoutProps) {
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
      {titleAction ? <View style={styles.titleRow}><Text style={styles.titleInRow}>{title}</Text><Pressable accessibilityRole="button" onPress={titleAction.onPress} style={styles.filterButton}><Text style={styles.filterButtonGlyph}>≡</Text><Text style={styles.filterButtonText}>{titleAction.label}</Text></Pressable></View> : <Text style={styles.title}>{title}</Text>}
      {subtitle ? <Text style={styles.subtitle}>{subtitle}</Text> : null}
    </>
  );

  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <View style={styles.screen}>
        <View>{content}{fixedContent}</View>
        {scroll ? <ScrollView style={styles.scrollView} contentContainerStyle={styles.scroll} keyboardShouldPersistTaps="handled" showsVerticalScrollIndicator={false}>{children}</ScrollView> : children}
        {footer ? <View style={styles.stickyFooter}>{footer}</View> : null}
      </View>
    </SafeAreaView>
  );
}
