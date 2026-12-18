import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { Panel } from '../../../shared/components/Panel';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatCurrency } from '../../salary/viewmodels/salaryPayslipList';
import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';
import type { PetrolCardStatement } from '../models/PetrolCardStatement';
import { benefitStatementMonth } from '../viewmodels/petrolCardStatements';
import { petrolEmployeeContribution } from '../viewmodels/petrolCompanyLimit';
import { petrolUnit } from '../viewmodels/petrolTransactionPresentation';

interface PetrolStatementSummaryProps {
  card: PetrolCardBenefit;
  statement: PetrolCardStatement;
  onEditLimit: () => void;
}

export function PetrolStatementSummary({ card, statement, onEditLimit }: PetrolStatementSummaryProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const { width, fontScale } = useWindowDimensions();
  const stacked = width < 320 || fontScale > 1.25;
  const hasLimit = Number.isFinite(card.companyLimit);
  const metric = (label: string, value: string | undefined) => (
    <View style={styles.metric}>
      <Text style={[typography.body, { color: colors.muted }]}>{label}</Text>
      <Text style={[typography.contentHeading, { color: value ? colors.text : colors.muted }]}>{value ?? 'Not available'}</Text>
    </View>
  );

  return <Panel style={styles.card}>
    <View style={styles.line}>
      <View style={styles.identity}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{statement.companyName || 'Petrol card statement'}</Text>
        <View style={styles.provider}>
          <BankProviderIcon provider={card.provider} />
          <Text style={[typography.body, styles.identity, { color: colors.text }]}>{bankProviderPresentation(card.provider).label}</Text>
        </View>
      </View>
      <AppArtwork name="fuel" size={56} />
    </View>
    <View style={[styles.total, { borderColor: colors.softBorder }]}>
      <View style={styles.period}>
        <Text style={[typography.body, { color: colors.muted }]}>Statement total</Text>
        <Text style={[typography.body, { color: colors.informationText }]}>{benefitStatementMonth(statement.statementMonth)}</Text>
      </View>
      <Text style={[typography.display, { color: colors.text }]}>{formatCurrency(statement.totalAmount)}</Text>
    </View>
    <View style={[styles.grid, stacked && styles.stacked]}>
      <View style={[styles.column, stacked && styles.stackedColumn]}>
        <View style={styles.line}>
          {metric('Company limit', hasLimit ? formatCurrency(card.companyLimit) : 'Not set')}
          <Pressable accessibilityRole="button" accessibilityLabel="Edit company limit"
            onPress={() => { recordInteraction(); onEditLimit(); }}
            style={({ pressed }) => [styles.edit, { backgroundColor: colors.informationSurface, borderColor: colors.softBorder },
              pressed && styles.pressed]}>
            <AppArtwork name="edit" size={23} />
          </Pressable>
        </View>
        {metric('Fuel added', petrolUnit(statement.usage?.litresFuelled, 'L'))}
      </View>
      <View style={[styles.column, stacked ? styles.stackedColumn : styles.secondary, { borderColor: colors.softBorder }]}>
        {metric('Your contribution', hasLimit ? formatCurrency(petrolEmployeeContribution(statement.totalAmount, card.companyLimit)) : undefined)}
        {metric('Distance covered', petrolUnit(statement.usage?.kilometresCovered, 'km'))}
      </View>
    </View>
  </Panel>;
}

const styles = StyleSheet.create({
  card: { gap: spacing.lg },
  line: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  identity: { flex: 1, minWidth: 0, gap: spacing.sm },
  provider: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  total: { borderTopWidth: StyleSheet.hairlineWidth, borderBottomWidth: StyleSheet.hairlineWidth, paddingVertical: spacing.md, gap: spacing.xs },
  period: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm },
  grid: { flexDirection: 'row', flexWrap: 'wrap', rowGap: spacing.md },
  column: { flex: 1, minWidth: 0, paddingEnd: spacing.sm, gap: spacing.md },
  stacked: { flexDirection: 'column' },
  stackedColumn: { flex: 0, paddingEnd: 0 },
  secondary: { borderStartWidth: StyleSheet.hairlineWidth, paddingStart: spacing.md, paddingEnd: 0 },
  metric: { flex: 1, minWidth: 0, gap: spacing.xs },
  edit: { width: 44, height: 44, borderRadius: radius.md, borderWidth: 1, alignItems: 'center', justifyContent: 'center' },
  pressed: { opacity: 0.72 },
});
