import type { ReactNode } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { AccountIdentity } from '../models/AccountIdentity';
import { maskedPortfolioNumber, portfolioProviderLabel } from '../viewmodels/accountPortfolio';

export function AccountBrandRow({ identity, name, action }: { identity: AccountIdentity; name?: string; action?: ReactNode }) {
  const { colors } = useAppTheme();
  const provider = portfolioProviderLabel(identity.provider);
  const masked = maskedPortfolioNumber(identity.accountNumber);
  return (
    <View style={styles.row}>
      <BankProviderIcon provider={identity.provider} />
      <View style={styles.copy}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{name || provider}</Text>
        {name ? <Text style={[typography.caption, { color: colors.muted }]}>{provider} · {masked}</Text> : null}
      </View>
      {name ? action : <Text style={[typography.caption, { color: colors.muted }]}>{masked}</Text>}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm },
  copy: { flexGrow: 1, flexBasis: 115, flexShrink: 1, minWidth: 0, gap: spacing.xs },
});
