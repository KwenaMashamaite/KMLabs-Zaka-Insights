import { useMemo } from "react";

import type { Account } from "../../api/types";
import { Dropdown, MultiSelectDropdown } from "../../shared/Dropdown";

export interface TransactionFiltersState {
  readonly providers: string[];
  readonly accounts: string[];
  readonly month: string;
  readonly fromDate: string;
  readonly toDate: string;
  readonly categories: string[];
  readonly description: string;
  readonly flow: string;
  readonly minAmount: string;
  readonly maxAmount: string;
}

interface TransactionFiltersProps {
  readonly value: TransactionFiltersState;
  readonly accounts: readonly Account[];
  readonly providers: readonly string[];
  readonly transactionCategories: readonly string[];
  readonly onChange: (value: TransactionFiltersState) => void;
  readonly onClear: () => void;
}

const providerName = (value: string) =>
  value.charAt(0).toUpperCase() + value.slice(1);
const monthLabel = (value: string) =>
  new Date(`${value}-01T00:00:00`).toLocaleDateString("en-ZA", {
    month: "long",
    year: "numeric",
  });

export function createInitialTransactionFilters(
  today = new Date(),
): TransactionFiltersState {
  const month = `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, "0")}`;
  const fromDate = `${month}-01`;
  const toDate = `${month}-${String(today.getDate()).padStart(2, "0")}`;
  return {
    providers: [],
    accounts: [],
    month,
    fromDate,
    toDate,
    categories: [],
    description: "",
    flow: "",
    minAmount: "",
    maxAmount: "",
  };
}

export function TransactionFilters({
  value,
  accounts,
  providers,
  transactionCategories,
  onChange,
  onClear,
}: TransactionFiltersProps) {
  const categoryOptions = useMemo(
    () =>
      [...new Set(transactionCategories.filter(Boolean))].sort((left, right) =>
        left.localeCompare(right),
      ),
    [transactionCategories],
  );
  const months = useMemo(
    () =>
      Array.from({ length: 24 }, (_, index) => {
        const date = new Date();
        date.setDate(1);
        date.setMonth(date.getMonth() - index);
        return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}`;
      }),
    [],
  );
  const patch = (next: Partial<TransactionFiltersState>) =>
    onChange({ ...value, ...next });
  const accountOptions = useMemo(
    () =>
      accounts.map((account) => ({
        value: `${account.provider}:${account.accountNumber}`,
        label: `${providerName(account.provider)} - ${account.accountNumber} - ${account.accountType}`,
      })),
    [accounts],
  );

  return (
    <div className="d-flex flex-column transaction-filters-stack" role="group">
      <h3 className="transaction-filters-heading">Filters</h3>
      <div className="filter-grid transactions-filter-grid transactions-filter-grid-primary">
        <MultiSelectDropdown
          label="Banks"
          ariaLabel="Banks"
          className="transaction-filter-field"
          triggerClassName="transaction-filter-control"
          menuClassName="transaction-filter-popover transaction-filter-popover-floating"
          value={value.providers}
          options={providers.map((provider) => ({
            value: provider,
            label: providerName(provider),
          }))}
          allLabel="All banks"
          summary={
            value.providers.length === 1
              ? providerName(value.providers[0])
              : providers.length > 0 &&
                  value.providers.length === providers.length
                ? `${providers.length} banks`
                : value.providers.length
                  ? `${value.providers.length} banks`
                  : "All banks"
          }
          onChange={(selected) => patch({ providers: selected, accounts: [] })}
        />
        <MultiSelectDropdown
          label="Accounts"
          ariaLabel="Accounts"
          className="transaction-filter-field"
          triggerClassName="transaction-filter-control"
          menuClassName="transaction-filter-popover transaction-filter-popover-floating"
          value={value.accounts}
          options={accountOptions}
          allLabel="All accounts"
          summary={
            value.accounts.length === 0 ||
            value.accounts.length === accountOptions.length
              ? "All accounts"
              : value.accounts.length === 1
                ? (accountOptions.find(
                    (option) => option.value === value.accounts[0],
                  )?.label ?? value.accounts[0])
                : value.accounts.length
                  ? `${value.accounts.length} accounts`
                  : "All accounts"
          }
          onChange={(selected) => patch({ accounts: selected })}
        />
        <div
          className={`date-filter-group${value.month === "custom" ? " custom-date-filter-group" : ""}`}
        >
          <Dropdown
            label="Month"
            ariaLabel="Month"
            className="transaction-filter-field"
            triggerClassName="transaction-filter-control"
            menuClassName="transaction-filter-popover transaction-filter-popover-floating"
            value={value.month === "custom" ? "custom" : value.month}
            options={[
              ...months.map((month) => ({
                value: month,
                label: monthLabel(month),
              })),
              { value: "custom", label: "Custom date" },
            ]}
            onChange={(selected) => {
              if (selected === "custom") {
                patch({ month: "custom" });
                return;
              }
              const fromDate = `${selected}-01`;
              const [year, month] = selected.split("-").map(Number);
              const current = new Date();
              const day =
                year === current.getFullYear() &&
                month === current.getMonth() + 1
                  ? current.getDate()
                  : new Date(year, month, 0).getDate();
              patch({
                month: selected,
                fromDate,
                toDate: `${selected}-${String(day).padStart(2, "0")}`,
              });
            }}
          />
          {value.month === "custom" && (
            <>
              <FilterDate
                label="From"
                value={value.fromDate}
                onChange={(fromDate) => patch({ fromDate })}
              />
              <FilterDate
                label="To"
                value={value.toDate}
                onChange={(toDate) => patch({ toDate })}
              />
            </>
          )}
        </div>
      </div>
      <div className="filter-grid transactions-filter-grid transactions-filter-grid-secondary">
        <MultiSelectDropdown
          label="Category"
          ariaLabel="Category"
          className="transaction-filter-field"
          triggerClassName="transaction-filter-control"
          menuClassName="transaction-filter-popover transaction-filter-popover-floating"
          value={value.categories}
          options={categoryOptions.map((option) => ({
            value: option,
            label: option,
          }))}
          allLabel="All categories"
          searchPlaceholder="Search categories"
          summary={
            value.categories.length === 0 ||
            value.categories.length === categoryOptions.length
              ? "All categories"
              : value.categories.length === 1
                ? value.categories[0]
                : `${value.categories.length} categories`
          }
          onChange={(categories) => patch({ categories })}
        />
        <label className="transaction-filter-native-field">
          <span>Description</span>
          <input
            aria-label="Description"
            value={value.description}
            onChange={(event) => patch({ description: event.target.value })}
          />
        </label>
        <Dropdown
          label="Flow"
          ariaLabel="Flow"
          className="transaction-filter-field"
          triggerClassName="transaction-filter-control"
          menuClassName="transaction-filter-popover transaction-filter-popover-floating"
          value={value.flow}
          options={[
            { value: "", label: "All" },
            { value: "1", label: "Money in" },
            { value: "2", label: "Money out" },
          ]}
          onChange={(flow) => patch({ flow })}
        />
        <label className="transaction-filter-native-field">
          <span>Min amount</span>
          <input
            aria-label="Min amount"
            type="number"
            min="0"
            step="any"
            value={value.minAmount}
            onChange={(event) => patch({ minAmount: event.target.value })}
          />
        </label>
        <label className="transaction-filter-native-field">
          <span>Max amount</span>
          <input
            aria-label="Max amount"
            type="number"
            min="0"
            step="any"
            value={value.maxAmount}
            onChange={(event) => patch({ maxAmount: event.target.value })}
          />
        </label>
      </div>
      <div className="filter-actions transaction-filter-actions">
        <button type="button" className="app-outline-button" onClick={onClear}>
          Clear
        </button>
      </div>
    </div>
  );
}

function FilterDate({
  label,
  value,
  onChange,
}: {
  readonly label: string;
  readonly value: string;
  readonly onChange: (value: string) => void;
}) {
  return (
    <label className="transaction-filter-native-field">
      <span>{label}</span>
      <input
        aria-label={label}
        type="date"
        value={value}
        onChange={(event) => onChange(event.target.value)}
      />
    </label>
  );
}
