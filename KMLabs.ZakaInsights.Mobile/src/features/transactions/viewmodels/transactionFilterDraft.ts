import type { TransactionAccount, TransactionFilterState, TransactionSort } from '../models/TransactionApiTypes';

export const measureBounds = [
  ['minimumAmount', 'maximumAmount', 'Amount'],
  ['minimumMoneyIn', 'maximumMoneyIn', 'Money in'],
  ['minimumMoneyOut', 'maximumMoneyOut', 'Money out'],
  ['minimumFee', 'maximumFee', 'Fees'],
  ['minimumBalance', 'maximumBalance', 'Balance'],
] as const;

export type MeasureField = typeof measureBounds[number][0 | 1];

export function accountKey(account: { provider: string; accountNumber: string }): string {
  return JSON.stringify([account.provider, account.accountNumber]);
}

export function availableAccounts(accounts: TransactionAccount[], providers: string[]): TransactionAccount[] {
  return providers.length ? accounts.filter((account) => providers.includes(account.provider)) : accounts;
}

export function selectedAccountKeys(accounts: TransactionAccount[], filter: TransactionFilterState): string[] {
  if (filter.accountSelections?.length) {
    return filter.accountSelections.map(accountKey);
  }

  return availableAccounts(accounts, filter.providers)
    .filter((account) => filter.accountNumbers.includes(account.accountNumber))
    .map(accountKey);
}

export function scopedAccounts(accounts: TransactionAccount[], filter: TransactionFilterState): TransactionAccount[] {
  const available = availableAccounts(accounts, filter.providers);
  const keys = selectedAccountKeys(accounts, filter);
  return keys.length ? available.filter((account) => keys.includes(accountKey(account))) : available;
}

export function hasSingleAccountScope(accounts: TransactionAccount[], filter: TransactionFilterState): boolean {
  return scopedAccounts(accounts, filter).length === 1;
}

export function withAccountKeys(filter: TransactionFilterState, accounts: TransactionAccount[], keys: string[]): TransactionFilterState {
  const selections = availableAccounts(accounts, filter.providers)
    .filter((account) => keys.includes(accountKey(account)))
    .map(({ provider, accountNumber }) => ({ provider, accountNumber }));
  return {
    ...filter,
    accountNumbers: Array.from(new Set(selections.map((account) => account.accountNumber))),
    accountSelections: selections,
  };
}

export function withProviders(filter: TransactionFilterState, accounts: TransactionAccount[], providers: string[]): TransactionFilterState {
  const keys = selectedAccountKeys(accounts, filter);
  const next = { ...filter, providers };
  return withAccountKeys(next, accounts, keys);
}

export function toggleMultipleSelection(values: string[], value: string): string[] {
  if (value === '*') {
    return [];
  }
  return values.includes(value) ? values.filter((item) => item !== value) : [...values, value];
}

export function validCalendarDate(value: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) {
    return false;
  }
  const date = new Date(value + 'T00:00:00.000Z');
  return Number.isFinite(date.getTime()) && date.toISOString().slice(0, 10) === value && !value.startsWith('0000');
}

export function validBound(value: string): boolean {
  const trimmed = value.trim();
  if (!trimmed) {
    return true;
  }
  const pattern = /^\d+(?:[.,]\d{1,2})?$/;
  const amount = Number(trimmed.replace(',', '.'));
  return pattern.test(trimmed) && Number.isSafeInteger(Math.round(amount * 100));
}

export function validatePeriod(fromDate: string, toDate: string): string | undefined {
  if (!validCalendarDate(fromDate.trim()) || !validCalendarDate(toDate.trim())) {
    return 'Enter valid start and end dates in YYYY-MM-DD format.';
  }
  if (fromDate.trim() > toDate.trim()) {
    return 'End date must be on or after the start date.';
  }
  return undefined;
}

export function validateTransactionFilter(filter: TransactionFilterState, singleAccount: boolean): Partial<Record<MeasureField | 'period' | 'scope', string>> {
  const errors: Partial<Record<MeasureField | 'period' | 'scope', string>> = {};
  if (filter.fromDate !== undefined || filter.toDate !== undefined) {
    const error = validatePeriod(filter.fromDate ?? '', filter.toDate ?? '');
    if (error) {
      errors.period = error;
    }
  } else if (!/^\d{4}-(0[1-9]|1[0-2])$/.test(filter.month)) {
    errors.period = 'Choose a valid period.';
  }

  for (const [minimum, maximum, label] of measureBounds) {
    const min = filter[minimum] ?? '';
    const max = filter[maximum] ?? '';
    if (!validBound(min)) {
      errors[minimum] = 'Enter a valid ' + label.toLowerCase() + ' amount.';
    }
    if (!validBound(max)) {
      errors[maximum] = 'Enter a valid ' + label.toLowerCase() + ' amount.';
    }
    if (!errors[minimum] && !errors[maximum] && min.trim() && max.trim() &&
      Number(min.replace(',', '.')) > Number(max.replace(',', '.'))) {
      errors[maximum] = 'Maximum must be at least the minimum.';
    }
  }

  if (!singleAccount && (filter.minimumBalance?.trim() || filter.maximumBalance?.trim() || filter.sort.sortBy === 7)) {
    errors.scope = 'Select one account to filter or sort by balance.';
  }
  return errors;
}

export function transactionMonthOptions(accounts: TransactionAccount[], filter: TransactionFilterState): string[] {
  const months = availableAccounts(accounts, filter.providers)
    .filter((account) => !filter.accountNumbers.length || selectedAccountKeys(accounts, filter).includes(accountKey(account)))
    .flatMap((account) => account.statementMonths ?? [])
    .map((month) => month.slice(0, 7))
    .filter((month) => /^\d{4}-(0[1-9]|1[0-2])$/.test(month));
  return Array.from(new Set([...months, filter.month].filter(Boolean))).sort((a, b) => b.localeCompare(a));
}

export function selectTransactionMonth(filter: TransactionFilterState, month: string): TransactionFilterState {
  return { ...filter, month, fromDate: undefined, toDate: undefined };
}

export function selectTransactionSort(filter: TransactionFilterState, sort: TransactionSort): TransactionFilterState {
  return { ...filter, sort: { ...sort } };
}

export function copyTransactionFilter(filter: TransactionFilterState): TransactionFilterState {
  return {
    ...filter,
    providers: [...filter.providers],
    accountNumbers: [...filter.accountNumbers],
    accountSelections: filter.accountSelections?.map((selection) => ({ ...selection })),
    sort: { ...filter.sort },
  };
}
export function validateTransactionDraft(filter: TransactionFilterState, accounts: TransactionAccount[]) {
  const errors = validateTransactionFilter(filter, hasSingleAccountScope(accounts, filter));
  const available = availableAccounts(accounts, filter.providers);
  const providers = new Set(accounts.map((account) => account.provider));
  const keys = selectedAccountKeys(accounts, filter);
  const unknownProvider = filter.providers.some((provider) => !providers.has(provider));
  const unknownAccount = keys.some((key) => !available.some((account) => accountKey(account) === key));
  const missingNumber = filter.accountNumbers.some((number) => !available.some((account) => account.accountNumber === number));
  if (unknownProvider || unknownAccount || missingNumber) {
    errors.scope = 'A selected bank or account is no longer available. Update the selection or clear the draft.';
  }
  return errors;
}

export function commitTransactionDraft(filter: TransactionFilterState, accounts: TransactionAccount[]): TransactionFilterState | undefined {
  return Object.keys(validateTransactionDraft(filter, accounts)).length ? undefined : copyTransactionFilter(filter);
}

/** A balance sort becomes invalid if the ledger no longer represents one account. */
export function normalizeTransactionSort(filter: TransactionFilterState, accounts: TransactionAccount[]): TransactionFilterState {
  return filter.sort.sortBy === 7 && !hasSingleAccountScope(accounts, filter)
    ? selectTransactionSort(filter, { sortBy: 1, direction: 2 })
    : filter;
}


/** Count criteria by filter group; a two-sided range is still one criterion. */
export function transactionFilterActivity(filter: TransactionFilterState, defaultMonth: string) {
  const hasBound = (minimum: MeasureField, maximum: MeasureField) =>
    Boolean(filter[minimum]?.trim() || filter[maximum]?.trim());
  const advanced = measureBounds.slice(1).filter(([minimum, maximum]) => hasBound(minimum, maximum)).length;
  const main = [
    filter.providers.length > 0,
    filter.accountNumbers.length > 0 || Boolean(filter.accountSelections?.length),
    filter.month !== defaultMonth || Boolean(filter.fromDate || filter.toDate),
    Boolean(filter.category.trim()), Boolean(filter.description.trim()), Boolean(filter.flow),
    hasBound('minimumAmount', 'maximumAmount'),
  ].filter(Boolean).length;
  return { total: main + advanced, advanced };
}

/** Clear applied or pending criteria without changing an independent valid sort. */
export function resetTransactionFilter(filter: TransactionFilterState, defaultMonth: string, accounts: TransactionAccount[]): TransactionFilterState {
  return normalizeTransactionSort({
    ...filter, providers: [], accountNumbers: [], accountSelections: [], month: defaultMonth,
    fromDate: undefined, toDate: undefined, category: '', description: '', flow: undefined,
    minimumAmount: '', maximumAmount: '', minimumMoneyIn: '', maximumMoneyIn: '',
    minimumMoneyOut: '', maximumMoneyOut: '', minimumFee: '', maximumFee: '',
    minimumBalance: '', maximumBalance: '',
  }, accounts);
}
