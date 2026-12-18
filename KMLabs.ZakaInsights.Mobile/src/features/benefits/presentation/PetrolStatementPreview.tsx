import { StyleSheet, Text, View, useWindowDimensions } from 'react-native';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { Panel } from '../../../shared/components/Panel';
import { getAppColors } from '../../../theme/appTheme';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { formatCurrency } from '../../salary/viewmodels/salaryPayslipList';
import type { PetrolCardStatement } from '../models/PetrolCardStatement';
import { benefitStatementMonth } from '../viewmodels/petrolCardStatements';
import { sortedPetrolTransactions } from '../viewmodels/petrolStatementDetail';
import { petrolTransactionDate, petrolTransactionLabel, petrolUnit } from '../viewmodels/petrolTransactionPresentation';

export interface PetrolStatementPreviewData {
  provider: string;
  statement: PetrolCardStatement;
}

// The paper stays light in either app theme, like the PDF it describes.
const paper = getAppColors('light');

export function PetrolStatementPreview({ provider, statement }: PetrolStatementPreviewData) {
  const { width, fontScale } = useWindowDimensions();
  const compact = width < 360 || fontScale > 1.25;
  const transactions = sortedPetrolTransactions(statement.transactions ?? [], 'oldest');
  const metrics = [
    { label: 'Statement total', value: formatCurrency(statement.totalAmount) },
    { label: 'Fuel added', value: petrolUnit(statement.usage?.litresFuelled, 'L') },
    { label: 'Distance', value: petrolUnit(statement.usage?.kilometresCovered, 'km') },
  ];

  return <Panel style={styles.paper}>
    <View style={styles.provider}>
      <BankProviderIcon provider={provider} />
      <Text style={[typography.segment, styles.name, { color: paper.text }]}>{bankProviderPresentation(provider).label}</Text>
    </View>
    <View style={[styles.block, styles.rule]}>
      <Text accessibilityRole="header" style={[typography.sectionTitle, { color: paper.text }]}>Petrol card statement</Text>
      <Text style={[typography.segment, { color: paper.informationText }]}>{benefitStatementMonth(statement.statementMonth)}</Text>
      {statement.companyName.trim() ? <Text style={[typography.body, { color: paper.text }]}>{statement.companyName}</Text> : null}
      {statement.vehicle?.vehicleDescription?.trim() ? <Text style={[typography.body, { color: paper.muted }]}>{statement.vehicle.vehicleDescription.trim()}</Text> : null}
    </View>
    <View style={[styles.summary, compact && styles.stacked]}>
      {metrics.map(({ label, value }) => <View key={label} style={!compact && styles.flex}>
        <Text style={[typography.caption, { color: paper.muted }]}>{label}</Text>
        <Text style={[typography.segment, { color: paper.text }]}>{value ?? 'Unavailable'}</Text>
      </View>)}
    </View>
    <View style={styles.block}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: paper.text }]}>Card activity</Text>
      {!transactions.length ? <Text style={[typography.body, { color: paper.muted }]}>No transactions were reported.</Text> : <>
        {!compact ? <View style={[styles.transaction, styles.columnHeader]}>
          <Text style={[typography.compactLabel, styles.date, { color: paper.actionText }]}>Date</Text>
          <Text style={[typography.compactLabel, styles.flex, { color: paper.actionText }]}>Description</Text>
          <Text style={[typography.compactLabel, styles.amount, { color: paper.actionText }]}>Amount</Text>
        </View> : null}
        {transactions.map((item, index) => <View key={item.id} style={[styles.transaction, index % 2 === 0 && styles.stripe]}>
          {compact ? <View style={[styles.flex, styles.block]}>
            <Text style={[typography.body, { color: paper.text }]}>{petrolTransactionLabel(item)}</Text>
            <Text style={[typography.caption, { color: paper.muted }]}>{petrolTransactionDate(item.transactionDate)}</Text>
          </View> : <>
            <Text style={[typography.caption, styles.date, { color: paper.muted }]}>{petrolTransactionDate(item.transactionDate)}</Text>
            <Text style={[typography.body, styles.flex, { color: paper.text }]}>{petrolTransactionLabel(item)}</Text>
          </>}
          <Text style={[typography.compactLabel, styles.amount, { color: paper.text }]}>{formatCurrency(item.totalAmount)}</Text>
        </View>)}
      </>}
    </View>
    <View style={[styles.total, styles.rule]}>
      <Text style={[typography.segment, { color: paper.text }]}>Statement total</Text>
      <Text style={[typography.segment, styles.amount, { color: paper.text }]}>{formatCurrency(statement.totalAmount)}</Text>
    </View>
    <Text style={[typography.caption, { color: paper.muted }]}>Statement preview. The original PDF may ask for your document password.</Text>
  </Panel>;
}

const styles = StyleSheet.create({
  paper: { backgroundColor: paper.solidSurface, borderColor: paper.softBorder, borderTopColor: paper.informationText, borderTopWidth: 4, gap: spacing.md },
  provider: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  name: { flexShrink: 1 },
  block: { gap: spacing.xs },
  rule: { borderTopWidth: StyleSheet.hairlineWidth, borderColor: paper.softBorder, paddingTop: spacing.sm },
  summary: { borderRadius: radius.sm, flexDirection: 'row', gap: spacing.md, padding: spacing.md, backgroundColor: paper.surfaceRaised },
  stacked: { flexDirection: 'column' },
  flex: { flex: 1, minWidth: 0 },
  date: { width: 64 },
  amount: { flexShrink: 1, textAlign: 'right', fontVariant: ['tabular-nums'] },
  transaction: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingHorizontal: spacing.sm, paddingVertical: spacing.xs },
  columnHeader: { backgroundColor: paper.action, borderRadius: radius.sm },
  stripe: { backgroundColor: paper.surfaceRaised },
  total: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', gap: spacing.sm },
});
