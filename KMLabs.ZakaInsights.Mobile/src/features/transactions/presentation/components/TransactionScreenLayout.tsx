import { ReactNode } from 'react';
import { ScrollView, StatusBar, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { createTransactionStyles } from '../transactionStyles';

interface TransactionScreenLayoutProps {
  children: ReactNode;
  eyebrow?: string;
  title: string;
  description: string;
  subtitle?: string;
  onBack?: () => void;
  headerAction?: { label: string; onPress: () => void };
  titleAction?: { label: string; onPress: () => void };
  fixedContent?: ReactNode;
  footer?: ReactNode;
  scroll?: boolean;
}

export function TransactionScreenLayout({ children, eyebrow, title, description, subtitle, onBack, headerAction, titleAction, fixedContent, footer, scroll = true }: TransactionScreenLayoutProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createTransactionStyles(colors);
  const content = <ScreenHeader eyebrow={eyebrow} title={title} description={description} subtitle={subtitle} onBack={onBack}
    action={headerAction ? <ActionButton label={headerAction.label} onPress={headerAction.onPress} variant="secondary" /> : undefined}
    titleAction={titleAction ? <ActionButton label={titleAction.label} onPress={titleAction.onPress} variant="secondary" /> : undefined} />;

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
