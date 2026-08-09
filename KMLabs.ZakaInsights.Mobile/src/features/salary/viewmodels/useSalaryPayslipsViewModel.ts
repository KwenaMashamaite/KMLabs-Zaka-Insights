import { useCallback, useMemo, useState } from 'react';
import { PaySlip } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';

export interface SalaryPayslipsViewModel {
  error: string | null;
  filteredPaySlips: PaySlip[];
  isLoading: boolean;
  providers: string[];
  reload: () => Promise<void>;
  search: string;
  selectedProvider: string;
  setSearch: (value: string) => void;
  setSelectedProvider: (value: string) => void;
}

const allProviders = 'All';

export function useSalaryPayslipsViewModel(client: ISalaryApiClient): SalaryPayslipsViewModel {
  const [paySlips, setPaySlips] = useState<PaySlip[]>([]);
  const [selectedProvider, setSelectedProvider] = useState(allProviders);
  const [search, setSearch] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const reload = useCallback(async () => {
    const controller = new AbortController();
    setIsLoading(true);
    setError(null);

    try {
      setPaySlips(await client.getPaySlips(controller.signal));
    } catch (requestError) {
      if (requestError instanceof Error && requestError.name === 'AbortError') {
        return;
      }

      setPaySlips([]);
      setError(requestError instanceof Error ? requestError.message : 'Payslips could not be loaded.');
    } finally {
      setIsLoading(false);
    }
  }, [client]);

  const providers = useMemo(
    () => [allProviders, ...Array.from(new Set(paySlips.map((paySlip) => paySlip.provider))).sort()],
    [paySlips],
  );

  const filteredPaySlips = useMemo(() => {
    const normalizedSearch = search.trim().toLowerCase();

    return paySlips
      .filter((paySlip) => selectedProvider === allProviders || paySlip.provider.toLowerCase() === selectedProvider.toLowerCase())
      .filter((paySlip) => {
        if (!normalizedSearch) {
          return true;
        }

        return [
          paySlip.provider,
          formatSalaryMonth(paySlip.salaryMonth),
          ...paySlip.costToCompanyItems.flatMap((item) => [item.name, item.description ?? '']),
          ...paySlip.earnings.flatMap((item) => [item.name, item.description ?? '']),
          ...paySlip.deductions.flatMap((item) => [item.name, item.description ?? '']),
        ].some((value) => value.toLowerCase().includes(normalizedSearch));
      })
      .sort((left, right) => new Date(right.salaryMonth).getTime() - new Date(left.salaryMonth).getTime());
  }, [paySlips, search, selectedProvider]);

  return {
    error,
    filteredPaySlips,
    isLoading,
    providers,
    reload,
    search,
    selectedProvider,
    setSearch,
    setSelectedProvider,
  };
}

export function formatSalaryMonth(value: string): string {
  return new Date(value).toLocaleDateString('en-ZA', { month: 'long', year: 'numeric' });
}

export function formatCurrency(value: number): string {
  return `R${value.toLocaleString('en-ZA', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
}
