export function formatCurrency(value: number): string {
  return `R${value.toLocaleString('en-ZA', { maximumFractionDigits: 2, minimumFractionDigits: 2 })}`;
}

export function formatMonth(value: string): string {
  return new Date(value).toLocaleDateString('en-ZA', { month: 'short', year: 'numeric' });
}

export function formatLongMonth(value: string): string {
  return new Date(value).toLocaleDateString('en-ZA', { month: 'long', year: 'numeric' });
}

export function formatDate(value: string | null | undefined): string {
  if (!value) {
    return 'Not set';
  }

  return new Date(value).toLocaleDateString('en-ZA', { day: '2-digit', month: 'short', year: 'numeric' });
}

export function formatShortDate(value: string): string {
  return new Date(value).toLocaleDateString('en-ZA', { day: '2-digit', month: 'short' });
}

export function formatDayMonth(value: string | null | undefined): string {
  if (!value) {
    return 'Not set';
  }

  return new Date(value).toLocaleDateString('en-ZA', { day: '2-digit', month: 'short' });
}

export function formatInputDate(value: Date): string {
  return `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}`;
}

export function monthInputDate(value: string): string {
  const date = new Date(value);
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-01`;
}

export function monthKey(value: string): string {
  const date = new Date(value);
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}`;
}

export function addMonths(value: Date, months: number): Date {
  const result = new Date(value);
  result.setMonth(result.getMonth() + months);
  return result;
}

export function clampPercentage(value: number): number {
  return Math.max(0, Math.min(100, value));
}

export function transactionAmount(value: number): number {
  return Math.abs(value);
}
