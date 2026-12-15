import { Image, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatMoney } from '../../transactions/viewmodels/transactionFormatting';

export function SavingsBalancePanel({ total, count, illustration = false }: {
  total: number;
  count: number;
  illustration?: boolean;
}) {
  const { colors } = useAppTheme();
  const { width, fontScale } = useWindowDimensions();
  const showImage = illustration && width >= 360 && fontScale < 1.3;

  return (
    <Panel style={styles.panel}>
      <View style={styles.copy}>
        <Text style={[typography.compactLabel, { color: colors.muted }]}>Total savings</Text>
        <Text accessibilityRole="header" style={[styles.amount, { color: colors.text }]}>{formatMoney(total)}</Text>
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
          style={styles.image}
        />
      ) : null}
    </Panel>
  );
}

const styles = StyleSheet.create({
  panel: { alignItems: 'center', borderRadius: radius.xl, flexDirection: 'row', gap: spacing.sm, minHeight: 112 },
  copy: { flex: 1, gap: spacing.xs, minWidth: 0 },
  amount: { ...typography.contentHeading },
  image: { height: 76, width: 76 },
});
