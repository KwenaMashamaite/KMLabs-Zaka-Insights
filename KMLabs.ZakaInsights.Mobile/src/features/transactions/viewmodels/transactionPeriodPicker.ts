export const monthNames = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

export function monthForYear(year: string, month: number) {
  return year + '-' + String(month).padStart(2, '0');
}

export function periodYears(months: readonly string[]) {
  return [...new Set(months.map((month) => month.slice(0, 4)))].sort();
}

export function shiftCalendarMonth(month: string, direction: number) {
  const [year, number] = month.split('-').map(Number);
  const date = new Date(Date.UTC(year, number - 1 + direction, 1));
  return date.toISOString().slice(0, 7);
}

/** Monday-first calendar; ISO dates avoid device-time-zone and DST shifts. */
export function calendarMonthDates(month: string): Array<string | null> {
  const [year, number] = month.split('-').map(Number);
  const first = new Date(Date.UTC(year, number - 1, 1));
  const offset = (first.getUTCDay() + 6) % 7;
  const days = new Date(Date.UTC(year, number, 0)).getUTCDate();
  const cells: Array<string | null> = Array(offset).fill(null);
  for (let day = 1; day <= days; day++) cells.push(month + '-' + String(day).padStart(2, '0'));
  while (cells.length % 7) cells.push(null);
  return cells;
}

export function chooseRangeDate(range: { fromDate: string; toDate: string; field: 'start' | 'end' }, date: string) {
  if (range.field === 'start') {
    return { fromDate: date, toDate: date > range.toDate ? '' : range.toDate, field: 'end' as const };
  }
  return date < range.fromDate
    ? { fromDate: date, toDate: range.fromDate, field: 'start' as const }
    : { fromDate: range.fromDate || date, toDate: date, field: 'start' as const };
}
