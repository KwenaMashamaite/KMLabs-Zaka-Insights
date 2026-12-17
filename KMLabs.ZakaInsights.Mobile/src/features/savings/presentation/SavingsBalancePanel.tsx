import type { ReactNode } from 'react';
import { Image, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';

export function SavingsBalancePanel({ total, count, illustration = false, accountSelector }: {
  total: number;
  count: number;
  illustration?: boolean;
  accountSelector?: ReactNode;
}) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const compact = width < 370 || fontScale >= 1.3;
  const showImage = illustration && (!!accountSelector || !compact);

  return (
    <Panel style={accountSelector ? styles.hero : styles.panel}>
      {accountSelector}
      <View style={[styles.balance, !!accountSelector && compact && styles.stacked]}>
        <View style={styles.copy}>
          <Text style={[typography.compactLabel, { color: colors.muted }]}>Total savings</Text>
          <Text accessibilityRole="header" style={[styles.amount, !!accountSelector && styles.heroAmount, { color: colors.text }]}>{formatMoney(total)}</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>
            {count} {count === 1 ? 'savings account' : 'savings accounts'}
          </Text>
        </View>
        {showImage ? (
          <Image
            accessibilityElementsHidden
            importantForAccessibility="no"
            resizeMode="contain"
            source={require('../../../../assets/intro-budget-jar.webp')}
            style={[styles.image, !!accountSelector && styles.heroImage, compact && styles.compactImage]}
          />
        ) : null}
      </View>
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { justifyContent: 'center', borderRadius: radius.xl, minHeight: 112 },
  hero: { borderRadius: radius.xl, gap: spacing.md },
  balance: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  stacked: { flexDirection: 'column', alignItems: 'stretch' },
  heroAmount: { ...typography.display, fontVariant: ['tabular-nums'] },
  heroImage: { height: 108, width: 108, flexShrink: 0 },
  compactImage: { height: 72, width: 72, alignSelf: 'flex-end' },
  copy: { flex: 1, gap: spacing.xs, minWidth: 0 },
  amount: { ...typography.contentHeading },
  image: { height: 76, width: 76 },
});
