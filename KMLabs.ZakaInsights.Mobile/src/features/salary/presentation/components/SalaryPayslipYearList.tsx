import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { PaySlip } from '../../models/PaySlip';
import { groupPayslipsByYear, payslipMonth } from '../../viewmodels/salaryPayslipList';

interface SalaryPayslipYearListProps {
  paySlips: PaySlip[];
  filtered: boolean;
  onOpen: (paySlip: PaySlip) => void;
}

export function SalaryPayslipYearList({ paySlips, filtered, onOpen }: SalaryPayslipYearListProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const [overrides, setOverrides] = useState<Record<string, boolean>>({});
  const years = groupPayslipsByYear(paySlips);

  return (
    <View style={styles.years}>
      {years.map(({ year, monthCount, entries }, index) => {
        const key = year ?? 'unknown';
        const title = year ?? 'Date unavailable';
        const count = year ? `${monthCount} ${monthCount === 1 ? 'month' : 'months'}` : undefined;
        const expanded = overrides[key] ?? (filtered || index === 0);
        return (
          <View key={key} style={[styles.year, !expanded && styles.divider, { borderColor: colors.softBorder }]}>
            <Pressable accessibilityRole="button" accessibilityLabel={count ? `${title}, ${count}` : title}
              accessibilityState={{ expanded }}
              onPress={() => { recordInteraction(); setOverrides((current) => ({ ...current, [key]: !expanded })); }}
              style={({ pressed }) => [styles.yearHeader, pressed && styles.pressed]}>
              <Text style={[typography.sheetTitle, styles.copy, { color: colors.text }]}>{title}</Text>
              {count ? <Text style={[typography.body, styles.count, { color: colors.muted }]}>{count}</Text> : null}
              <View style={expanded ? styles.flipped : undefined}>
                <ControlIcon name="chevron-down" color={colors.text} size={16} />
              </View>
            </Pressable>
            {expanded ? <View style={styles.cards}>{entries.map((paySlip) => {
              const month = payslipMonth(paySlip.salaryMonth);
              const dateLabel = month ? `${month.name} ${month.year}` : 'Date unavailable';
              return (
                <Pressable key={`${paySlip.provider}:${paySlip.id}:${paySlip.salaryMonth}`} accessibilityRole="button"
                  accessibilityLabel={`${dateLabel}, ${paySlip.provider}`}
                  onPress={() => { recordInteraction(); onOpen(paySlip); }}
                  style={({ pressed }) => pressed && styles.pressed}>
                  <Panel style={styles.row}>
                    <View style={styles.artwork} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
                      <AppArtwork name="calendar" size={44} />
                      {month ? <Text allowFontScaling={false} style={[styles.monthNumber,
                        { backgroundColor: colors.action, color: colors.actionText }]}>{month.number}</Text> : null}
                    </View>
                    <View style={styles.copy}>
                      <Text style={[typography.contentHeading, { color: colors.text }]}>{month?.name ?? 'Payslip'}</Text>
                      <Text style={[typography.body, { color: colors.muted }]}>{paySlip.provider}</Text>
                    </View>
                    <ControlIcon name="chevron-right" color={colors.muted} size={17} />
                  </Panel>
                </Pressable>
              );
            })}</View> : null}
          </View>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  years: { gap: spacing.sm },
  year: { gap: spacing.sm },
  divider: { borderBottomWidth: StyleSheet.hairlineWidth },
  yearHeader: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: 48, paddingHorizontal: spacing.xs },
  count: { textAlign: 'right', flexShrink: 1 },
  flipped: { transform: [{ rotate: '180deg' }] },
  pressed: { opacity: 0.76 },
  cards: { gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  copy: { flex: 1, minWidth: 0 },
  artwork: { width: 44, height: 44, alignItems: 'center' },
  monthNumber: { position: 'absolute', bottom: 6, minWidth: 23, borderRadius: radius.sm,
    textAlign: 'center', fontSize: 12, lineHeight: 16, fontWeight: '800', fontVariant: ['tabular-nums'] },
});
