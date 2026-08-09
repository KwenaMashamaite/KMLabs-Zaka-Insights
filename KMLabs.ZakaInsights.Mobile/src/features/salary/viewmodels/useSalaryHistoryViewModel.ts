import { useCallback, useEffect, useMemo, useState } from 'react';
import { PaySlip, SalaryHistoryMetric, SalaryHistoryPeriod, SalaryHistoryPoint } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';

export interface SalaryHistoryViewModel {
  error: string | null;
  fromDate: string;
  isLoading: boolean;
  metric: SalaryHistoryMetric;
  period: SalaryHistoryPeriod;
  points: SalaryHistoryPoint[];
  providers: string[];
  selectedProvider: string;
  summaryLabel: string;
  summaryValue: string;
  toDate: string;
  setFromDate: (value: string) => void;
  setMetric: (value: SalaryHistoryMetric) => void;
  setPeriod: (value: SalaryHistoryPeriod) => void;
  setSelectedProvider: (value: string) => void;
  setToDate: (value: string) => void;
}

const allProviders = 'All';

export function useSalaryHistoryViewModel(client: ISalaryApiClient): SalaryHistoryViewModel {
  const [paySlips, setPaySlips] = useState<PaySlip[]>([]);
  const [selectedProvider, setSelectedProvider] = useState(allProviders);
  const [period, setPeriod] = useState<SalaryHistoryPeriod>('6months');
  const [metric, setMetric] = useState<SalaryHistoryMetric>('all');
  const [fromDate, setFromDate] = useState(() => formatInputDate(addMonths(new Date(), -5)));
  const [toDate, setToDate] = useState(() => formatInputDate(new Date()));
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setIsLoading(true);

    void client.getPaySlips(controller.signal)
      .then(setPaySlips)
      .catch((requestError: unknown) => {
        if (requestError instanceof Error && requestError.name === 'AbortError') {
          return;
        }

        setError(requestError instanceof Error ? requestError.message : 'Salary history could not be loaded.');
      })
      .finally(() => setIsLoading(false));

    return () => controller.abort();
  }, [client]);

  const providers = useMemo(
    () => [allProviders, ...Array.from(new Set(paySlips.map((paySlip) => paySlip.provider))).sort()],
    [paySlips],
  );

  const filteredPaySlips = useMemo(
    () => paySlips.filter((paySlip) => selectedProvider === allProviders || paySlip.provider.toLowerCase() === selectedProvider.toLowerCase()),
    [paySlips, selectedProvider],
  );

  const points = useMemo(
    () => buildHistoryPoints(filteredPaySlips, period, fromDate, toDate),
    [filteredPaySlips, fromDate, period, toDate],
  );

  const summaryLabel = metric === 'all' ? 'Four metrics' : metricLabel(metric);
  const summaryValue = metric === 'all'
    ? points.length > 0 ? `${formatShortMonth(points[0].month)} – ${formatShortMonth(points[points.length - 1].month)}` : 'No data'
    : formatCurrency(latestMetricValue(points, metric));

  const changeProvider = useCallback((value: string) => setSelectedProvider(value), []);

  return {
    error,
    fromDate,
    isLoading,
    metric,
    period,
    points,
    providers,
    selectedProvider,
    summaryLabel,
    summaryValue,
    toDate,
    setFromDate,
    setMetric,
    setPeriod,
    setSelectedProvider: changeProvider,
    setToDate,
  };
}

export const salaryHistoryMetrics: Array<{ id: SalaryHistoryMetric; label: string }> = [
  { id: 'all', label: 'All' },
  { id: 'ctc', label: 'CTC' },
  { id: 'gross', label: 'Gross' },
  { id: 'nett', label: 'Nett' },
  { id: 'deductions', label: 'Deductions' },
];

export const salaryHistoryPeriods: Array<{ id: SalaryHistoryPeriod; label: string }> = [
  { id: '3months', label: 'Last 3 months' },
  { id: '6months', label: 'Last 6 months' },
  { id: '12months', label: 'Last 12 months' },
  { id: 'alltime', label: 'All time' },
  { id: 'custom', label: 'Custom date' },
];

function buildHistoryPoints(paySlips: PaySlip[], period: SalaryHistoryPeriod, fromDate: string, toDate: string): SalaryHistoryPoint[] {
  if (paySlips.length === 0) {
    return [];
  }

  const latestTime = paySlips.reduce((latest, paySlip) => Math.max(latest, new Date(paySlip.salaryMonth).getTime()), 0);
  const latestMonth = monthStart(new Date(latestTime));
  const earliestMonth = monthStart(new Date(Math.min(...paySlips.map((paySlip) => new Date(paySlip.salaryMonth).getTime()))));
  const start = periodStart(period, latestMonth, earliestMonth, fromDate);
  const end = period === 'custom' ? monthStart(parseInputDate(toDate) ?? latestMonth) : latestMonth;
  const monthly = new Map<string, SalaryHistoryPoint>();

  paySlips.forEach((paySlip) => {
    const month = monthStart(new Date(paySlip.salaryMonth));
    if (month < start || month > end) {
      return;
    }

    const key = month.toISOString();
    const current = monthly.get(key) ?? { ctc: 0, deductions: 0, gross: 0, month: month.toISOString(), nett: 0 };
    current.ctc += paySlip.costToCompany;
    current.gross += paySlip.grossPay;
    current.nett += paySlip.nettPay;
    current.deductions += paySlip.totalDeductions;
    monthly.set(key, current);
  });

  const points: SalaryHistoryPoint[] = [];
  for (let month = start; month <= end; month = addMonths(month, 1)) {
    points.push(monthly.get(month.toISOString()) ?? { ctc: 0, deductions: 0, gross: 0, month: month.toISOString(), nett: 0 });
  }

  return points;
}

function periodStart(period: SalaryHistoryPeriod, latestMonth: Date, earliestMonth: Date, customFromDate: string): Date {
  if (period === 'custom') {
    return monthStart(parseInputDate(customFromDate) ?? latestMonth);
  }

  if (period === '3months') {
    return addMonths(latestMonth, -2);
  }

  if (period === '6months') {
    return addMonths(latestMonth, -5);
  }

  if (period === '12months') {
    return addMonths(latestMonth, -11);
  }

  return earliestMonth;
}

function latestMetricValue(points: SalaryHistoryPoint[], metric: SalaryHistoryMetric): number {
  if (metric === 'all') {
    return 0;
  }

  const point = [...points].reverse().find((entry) => entry[metric] > 0);
  return point?.[metric] ?? 0;
}

function metricLabel(metric: SalaryHistoryMetric): string {
  return metric === 'ctc' ? 'Cost to company' : metric[0].toUpperCase() + metric.slice(1);
}

function addMonths(value: Date, months: number): Date {
  const result = new Date(value);
  result.setMonth(result.getMonth() + months);
  return result;
}

function monthStart(value: Date): Date {
  return new Date(value.getFullYear(), value.getMonth(), 1);
}

function parseInputDate(value: string): Date | null {
  const parsed = new Date(`${value}T00:00:00`);
  return Number.isNaN(parsed.getTime()) ? null : parsed;
}

function formatInputDate(value: Date): string {
  return `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}`;
}

function formatShortMonth(value: string): string {
  return new Date(value).toLocaleDateString('en-ZA', { month: 'short', year: 'numeric' });
}

function formatCurrency(value: number): string {
  return `R${value.toLocaleString('en-ZA', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
}
