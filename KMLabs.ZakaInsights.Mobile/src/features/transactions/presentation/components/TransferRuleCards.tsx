import { Icon, Pill } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { BankProviderIcon } from '../../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../../shared/components/bankProviderPresentation';
import { Panel } from '../../../../shared/components/Panel';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { maskedPortfolioNumber } from '../../../accounts/viewmodels/accountPortfolio';
import type { PersonalTransferRule } from '../../models/PersonalTransferRule';
import type { SystemTransferRule } from '../../models/SystemTransferRule';
import { builtInTransferName, transferRuleScope } from '../../viewmodels/transferRuleFormatting';

export function TransferRuleStatus({ enabled }: { enabled: boolean }) {
  return <Pill compact label={enabled ? 'Enabled' : 'Disabled'} tone={enabled ? 'positive' : 'neutral'} />;
}

export function TransferProvider({ provider, account, compact = false }: { provider: string; account?: string; compact?: boolean }) {
  const { colors } = useAppTheme();
  const providers = provider.split('→').map((item) => item.trim());
  return <View style={[styles.line, styles.wrap]}>
    {providers.map((item, index) => <View key={item + index} style={[styles.line, styles.shrink]}>
      {index > 0 ? <Icon name="arrowRight" size={15} color={colors.muted} /> : null}
      <BankProviderIcon provider={item} size={compact ? 20 : 34} />
      <Text style={[compact ? typography.caption : typography.body, styles.shrink, { color: compact ? colors.muted : colors.text }]}>
        {bankProviderPresentation(item).label}{account ? ' · ' + maskedPortfolioNumber(account) : ''}
      </Text>
    </View>)}
  </View>;
}

export function BuiltInTransferRuleCard({ rule, onPress }: { rule: SystemTransferRule; onPress: () => void }) {
  const { colors } = useAppTheme();
  const firstProvider = rule.provider.split('→')[0].trim();
  return <Panel onPress={onPress} style={styles.listItem}>
    <BankProviderIcon provider={firstProvider} size={36} />
    <View style={styles.copy}>
      <Text style={[typography.body, { color: colors.text, fontWeight: '700' }]}>{builtInTransferName(rule)}</Text>
      <Text style={[typography.caption, { color: colors.muted }]}>
        {rule.provider.split('→').map((item) => bankProviderPresentation(item).label).join(' → ')}
      </Text>
      <TransferRuleStatus enabled={rule.isEnabled} />
    </View>
    <Icon name="chevronRight" size={18} color={colors.muted} />
  </Panel>;
}

export function TransferAccountRoute({ rule }: { rule: PersonalTransferRule }) {
  const { colors } = useAppTheme();
  return <View style={[styles.line, styles.wrap]}>
    <TransferProvider provider={rule.sourceProvider} account={rule.sourceAccountNumber} compact />
    <Icon name="arrowRight" size={15} color={colors.muted} />
    <TransferProvider provider={rule.destinationProvider} account={rule.destinationAccountNumber} compact />
  </View>;
}

export function PersonalTransferRuleCard({ rule, onPress }: { rule: PersonalTransferRule; onPress: () => void }) {
  const { colors } = useAppTheme();
  return <Panel onPress={onPress} style={styles.listItem}>
    <View style={styles.copy}>
      <Text style={[typography.body, { color: colors.text, fontWeight: '700' }]}>{rule.name}</Text>
      <TransferAccountRoute rule={rule} />
      <Text style={[typography.caption, { color: colors.muted }]}>{transferRuleScope(rule)}</Text>
    </View>
    <Icon name="chevronRight" size={18} color={colors.muted} />
  </Panel>;
}

export function TransferDirection({ direction }: { direction: 'out' | 'in' }) {
  const { colors } = useAppTheme();
  const tint = colors.feedback[direction === 'out' ? 'info' : 'success'];
  return <View style={styles.line}>
    <View style={[styles.directionIcon, { backgroundColor: tint.surface, borderColor: tint.border }]}>
      <View style={{ transform: [{ rotate: direction === 'out' ? '-42deg' : '138deg' }] }}>
        <Icon name="arrowRight" size={16} color={tint.foreground} />
      </View>
    </View>
    <Text accessibilityRole="header" style={[typography.body, { color: colors.text, fontWeight: '700' }]}>
      {direction === 'out' ? 'Money out' : 'Money in'}
    </Text>
  </View>;
}

const styles = StyleSheet.create({
  listItem: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  line: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  wrap: { flexWrap: 'wrap' },
  shrink: { flexShrink: 1 },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  directionIcon: { width: 27, height: 27, borderWidth: 1, borderRadius: radius.sm, alignItems: 'center', justifyContent: 'center' },
});
