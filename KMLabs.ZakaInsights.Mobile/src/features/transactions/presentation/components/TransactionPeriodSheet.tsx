import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { SegmentedTabs } from '../../../../shared/components/SegmentedTabs';
import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import type { TransactionFilterState } from '../../models/TransactionApiTypes';
import { selectTransactionMonth, validatePeriod } from '../../viewmodels/transactionFilterDraft';
import { formatMonth, monthEnd, monthStart } from '../../viewmodels/transactionFormatting';
import { calendarMonthDates, chooseRangeDate, monthForYear, monthNames, periodYears, shiftCalendarMonth } from '../../viewmodels/transactionPeriodPicker';

interface TransactionPeriodSheetProps {
  filter: TransactionFilterState;
  months: string[];
  onClose: () => void;
  onConfirm: (filter: TransactionFilterState) => void;
}

const periodModes: Array<{ value: 'month' | 'custom'; label: string }> = [{ value: 'month', label: 'Month' }, { value: 'custom', label: 'Custom range' }];
const weekdays = ['Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa', 'Su'];
const dateLabel = (date: string) => date ? new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' }).format(new Date(date + 'T12:00:00Z')) : 'Choose date';

export function TransactionPeriodSheet({ filter, months, onClose, onConfirm }: TransactionPeriodSheetProps) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  const [mode, setMode] = useState<'month' | 'custom'>(filter.fromDate && filter.toDate ? 'custom' : 'month');
  const [year, setYear] = useState(filter.month.slice(0, 4));
  const [month, setMonth] = useState(filter.month);
  const [yearOpen, setYearOpen] = useState(false);
  const [range, setRange] = useState<{ fromDate: string; toDate: string; field: 'start' | 'end' }>({
    fromDate: filter.fromDate ?? monthStart(filter.month).slice(0, 10),
    toDate: filter.toDate ?? monthEnd(filter.month).slice(0, 10), field: 'start',
  });
  const [calendar, setCalendar] = useState(range.fromDate.slice(0, 7));
  const [calendarYears, setCalendarYears] = useState(false);
  const [calendarYear, setCalendarYear] = useState(calendar.slice(0, 4));
  const years = periodYears([...months, filter.month]);
  const dateYears = periodYears([...months, filter.month, calendar, range.fromDate, range.toDate].filter(Boolean));
  const error = mode === 'custom' && range.fromDate && range.toDate ? validatePeriod(range.fromDate, range.toDate) : undefined;
  const valid = mode === 'month' ? !yearOpen && months.includes(month) && month.startsWith(year + '-')
    : Boolean(range.fromDate && range.toDate && !error && !calendarYears);
  const confirm = () => {
    if (!valid) return;
    onConfirm(mode === 'custom'
      ? { ...filter, fromDate: range.fromDate, toDate: range.toDate }
      : selectTransactionMonth(filter, month));
  };
  const selectYear = (value: string) => {
    setYear(value); setYearOpen(false);
    if (!month.startsWith(value + '-')) setMonth('');
  };
  const changeYear = (step: number) => {
    const next = years[years.indexOf(year) + step];
    if (next) selectYear(next);
  };
  const button = (label: string, selected: boolean, onPress: () => void, disabled = false, key = label) =>
    <Pressable key={key} accessibilityRole="button" accessibilityLabel={label} accessibilityState={{ selected, disabled }} disabled={disabled}
      onPress={() => { interact(); onPress(); }} style={[styles.tile, { borderColor: selected ? colors.informationText : colors.softBorder,
        backgroundColor: selected ? colors.informationSurface : colors.solidSurfaceRaised, opacity: disabled ? 0.45 : 1 }]}>
      <Text style={[typography.caption, { color: selected ? colors.informationText : colors.text, fontWeight: selected ? '700' : '500', textAlign: 'center' }]}>{label}</Text>
    </Pressable>;
  const navigation = (label: string, previous: () => void, next: () => void, canPrevious: boolean, canNext: boolean, toggle: () => void) =>
    <View style={styles.navigation}>
      <ActionButton label="‹" accessibilityLabel="Previous" variant="secondary" style={styles.arrow} disabled={!canPrevious} onPress={previous} />
      <ActionButton label={label} trailingIcon="chevron-down" variant="secondary" style={styles.grow} onPress={toggle} />
      <ActionButton label="›" accessibilityLabel="Next" variant="secondary" style={styles.arrow} disabled={!canNext} onPress={next} />
    </View>;

  return <BottomSheet visible title="Choose a period" onClose={onClose}
    footer={<SheetActionFooter><ActionButton label="Apply period" disabled={!valid} onPress={confirm} /></SheetActionFooter>}>
    <SegmentedTabs label="Period type" options={periodModes} value={mode} onChange={(value) => { setMode(value); setYearOpen(false); setCalendarYears(false); }} />
    {mode === 'month' ? <>
      {yearOpen ? <>
        <ActionButton label="Choose year" variant="secondary" trailingIcon="chevron-down" onPress={() => setYearOpen(false)} />
        <View style={styles.grid}>{years.map((value) => button(value, year === value, () => selectYear(value)))}</View>
      </> : <>
        {navigation(year, () => changeYear(-1), () => changeYear(1), years.indexOf(year) > 0, years.indexOf(year) < years.length - 1, () => setYearOpen(true))}
        <View style={styles.grid}>{monthNames.map((label, i) => {
          const value = monthForYear(year, i + 1);
          return button(label, month === value, () => setMonth(value), !months.includes(value), value);
        })}</View>
      </>}
    </> : <>
      <View style={styles.navigation}>
        {(['start', 'end'] as const).map((field) => {
          const date = field === 'start' ? range.fromDate : range.toDate;
          const active = field === range.field;
          return <Pressable key={field} accessibilityRole="button" accessibilityState={{ selected: active }}
            accessibilityLabel={(field === 'start' ? 'Start date, ' : 'End date, ') + dateLabel(date)}
            onPress={() => { interact(); setRange((old) => ({ ...old, field })); if (date) setCalendar(date.slice(0, 7)); setCalendarYears(false); }}
            style={styles.grow}>
            <Panel variant={active ? 'selected' : 'default'} style={{ gap: spacing.xs }}>
              <Text style={[typography.caption, { color: colors.muted }]}>{field === 'start' ? 'Start date' : 'End date'}</Text>
              <Text style={[typography.body, { color: colors.text, fontWeight: '700' }]}>{dateLabel(date)}</Text>
            </Panel>
          </Pressable>;
        })}
      </View>
      <Panel style={{ gap: spacing.sm }}>
        {navigation(formatMonth(calendar), () => setCalendar(shiftCalendarMonth(calendar, -1)), () => setCalendar(shiftCalendarMonth(calendar, 1)),
          calendar > '1900-01', calendar < '9998-12', () => { setCalendarYear(calendar.slice(0, 4)); setCalendarYears(!calendarYears); })}
        {calendarYears ? <>
          <View style={styles.grid}>{dateYears.map((value) => button(value, calendarYear === value, () => setCalendarYear(value)))}</View>
          <View style={styles.grid}>{monthNames.map((label, i) => button(label, calendar === monthForYear(calendarYear, i + 1), () => {
            setCalendar(monthForYear(calendarYear, i + 1)); setCalendarYears(false);
          }))}</View>
        </> : <>
          <View style={styles.week}>{weekdays.map((label) => <Text key={label} style={[styles.dayLabel, typography.caption, { color: colors.muted }]}>{label}</Text>)}</View>
          <View style={styles.calendar}>{calendarMonthDates(calendar).map((date, i) => {
            if (!date) return <View key={i} style={styles.day} />;
            const endpoint = date === range.fromDate || date === range.toDate;
            const inside = range.toDate && date > range.fromDate && date < range.toDate;
            return <Pressable key={date} accessibilityRole="button" accessibilityLabel={dateLabel(date)} accessibilityState={{ selected: Boolean(endpoint || inside) }}
              style={[styles.day, { backgroundColor: endpoint ? colors.informationText : inside ? colors.informationSurface : 'transparent', borderRadius: endpoint ? radius.sm : 0 }]}
              onPress={() => { interact(); setRange((old) => chooseRangeDate(old, date)); }}>
              <Text style={[typography.caption, { color: endpoint ? colors.informationSurface : colors.text, fontWeight: endpoint ? '700' : '400' }]}>{Number(date.slice(-2))}</Text>
            </Pressable>;
          })}</View>
        </>}
      </Panel>
      {error ? <Text accessibilityLiveRegion="polite" style={[typography.caption, { color: colors.error }]}>{error}</Text> : null}
    </>}
  </BottomSheet>;
}

const styles = StyleSheet.create({
  navigation: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  arrow: { width: 44 }, grow: { flex: 1, minWidth: 0 },
  grid: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'space-between', rowGap: spacing.sm },
  tile: { width: '31.7%', minHeight: 46, paddingVertical: spacing.sm, paddingHorizontal: spacing.xs, borderWidth: 1, borderRadius: radius.md, alignItems: 'center', justifyContent: 'center' },
  week: { flexDirection: 'row' }, dayLabel: { flex: 1, textAlign: 'center' },
  calendar: { flexDirection: 'row', flexWrap: 'wrap' },
  day: { width: '14.285714%', minHeight: 43, justifyContent: 'center', alignItems: 'center' },
});
