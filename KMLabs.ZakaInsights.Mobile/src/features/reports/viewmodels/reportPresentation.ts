import type { BudgetReportItem, BudgetReportStatus } from '../models/BudgetReportItem';
import type { BudgetReportHistoryRow } from '../models/BudgetReportHistoryRow';
import type { ReportPeriod } from '../models/ReportPeriod';

const monthFormat = new Intl.DateTimeFormat('en-ZA', { month: 'long', year: 'numeric', timeZone: 'UTC' });
const shortMonth = new Intl.DateTimeFormat('en-ZA', { month: 'short', timeZone: 'UTC' });
const shortDate = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', timeZone: 'UTC' });
const fullDate = new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });
const date = (value: string) => new Date(value.slice(0, 10) + 'T12:00:00Z');
export const reportMonth = (value: string) => monthFormat.format(date(value.length === 7 ? value + '-01' : value));
export const reportMoney = (value: number) => 'R' + value.toLocaleString('en-ZA', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
export const reportUsage = (target: number, usage: number) => target > 0 ? usage.toLocaleString('en-ZA', { maximumFractionDigits: 1 }) + '%' : 'No target';
export const reportVariance = (value: number) => value === 0 ? 'On target' : reportMoney(Math.abs(value)) + (value > 0 ? ' over target' : ' below target');
export function reportPeriodDates(period: Pick<ReportPeriod, 'periodStartDate' | 'periodEndDate'>) {
  const start = period.periodStartDate;
  const end = period.periodEndDate;
  return (start.slice(0, 4) === end.slice(0, 4) ? shortDate : fullDate).format(date(start)) + ' – ' + fullDate.format(date(end));
}
export function reportToday(now = new Date()) {
  return [now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), String(now.getDate()).padStart(2, '0')].join('-');
}
export function reportPeriodIsCurrent(period: Pick<ReportPeriod, 'periodStartDate' | 'periodEndDate'>, today: string) {
  return period.periodStartDate.slice(0, 10) <= today && today <= period.periodEndDate.slice(0, 10);
}
export function reportStatusLabel(status: BudgetReportStatus | undefined, current: boolean): string {
  switch (status) {
    case 'Overspending': return current ? 'Needs attention' : 'Overspent';
    case 'DoingOkay': return current ? 'On track' : 'Went well';
    case 'TargetNotMet': return current ? 'Targets need attention' : 'Targets missed';
    case 'Underspending': return current ? 'Room to adjust' : 'Underspent';
    default: return 'Status unavailable';
  }
}
export function reportStatusTone(status: BudgetReportStatus | undefined): 'error' | 'success' | 'warning' | 'info' {
  return status === 'Overspending' || status === 'TargetNotMet' ? 'error'
    : status === 'DoingOkay' ? 'success' : status === 'Underspending' ? 'warning' : 'info';
}
export function itemVarianceLabel(row: Pick<BudgetReportItem, 'isMinimumAmount' | 'variance'>) {
  if (row.variance === 0) return 'On target';
  return reportMoney(Math.abs(row.variance)) + (row.isMinimumAmount
    ? (row.variance < 0 ? ' short' : ' above minimum') : (row.variance > 0 ? ' over' : ' below target'));
}

/** Keep separate periods for a shared calendar month, including in graph labels. */
export function reportHistoryLabels(rows: BudgetReportHistoryRow[]) {
  const chronological = [...rows].sort((a, b) => a.periodStartDate.localeCompare(b.periodStartDate) || a.budgetId - b.budgetId);
  const sameYear = chronological.every(row => row.month.slice(0, 4) === chronological[0]?.month.slice(0, 4));
  return chronological.map(row => {
    const group = chronological.filter(item => item.month.slice(0, 7) === row.month.slice(0, 7));
    const suffix = group.length > 1 ? ' ' + String.fromCharCode(65 + group.indexOf(row)) : '';
    const full = reportMonth(row.month) + (suffix ? ' ·' + suffix : '');
    const short = shortMonth.format(date(row.month)) + (sameYear ? '' : ' ' + row.month.slice(2, 4)) + suffix;
    return { row, full, short };
  });
}

export function historyRange(rows: BudgetReportHistoryRow[], months?: number) {
  if (!months || !rows.length) return rows;
  const index = (value: string) => Number(value.slice(0, 4)) * 12 + Number(value.slice(5, 7));
  const latest = Math.max(...rows.map(row => index(row.month)));
  return rows.filter(row => index(row.month) >= latest - months + 1);
}

export function historyInsight(row: BudgetReportHistoryRow, label: string, today: string) {
  const remaining = Math.round((date(row.periodEndDate).getTime() - date(today).getTime()) / 86400000);
  const statement = row.variance === 0 ? 'Spending matches the target for ' + label
    : label + ' spending is ' + reportVariance(row.variance);
  return statement + (reportPeriodIsCurrent(row, today) ? remaining === 0 ? ' on the final day of the period.'
    : ' with ' + remaining + (remaining === 1 ? ' day' : ' days') + ' left in the period.' : '.');
}
