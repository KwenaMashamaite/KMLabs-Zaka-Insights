import CallSplitRounded from "@mui/icons-material/CallSplitRounded";
import AddRounded from "@mui/icons-material/AddRounded";
import ArrowForwardRounded from "@mui/icons-material/ArrowForwardRounded";
import CloseRounded from "@mui/icons-material/CloseRounded";
import DeleteOutlineRounded from "@mui/icons-material/DeleteOutlineRounded";
import EditRounded from "@mui/icons-material/EditRounded";
import HistoryRounded from "@mui/icons-material/HistoryRounded";
import LabelRounded from "@mui/icons-material/LabelRounded";
import RestoreRounded from "@mui/icons-material/RestoreRounded";
import TuneRounded from "@mui/icons-material/TuneRounded";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";

import { api } from "../../api/apiClient";
import type {
  Account,
  CustomTransactionCategory,
  Transaction,
  TransactionCategory,
  TransactionQueryResult,
} from "../../api/types";
import { ErrorNotice } from "../../shared/ErrorNotice";
import { SearchableDropdown } from "../../shared/Dropdown";
import { FloatingPortal } from "../../shared/FloatingPortal";
import { LoadingView } from "../../shared/LoadingView";
import { money } from "../../shared/format";
import { useApiData } from "../../shared/useApiData";
import { CategoriesSubview } from "./CategoriesSubview";
import {
  TransactionFilters,
  createInitialTransactionFilters,
  type TransactionFiltersState,
} from "./TransactionFilters";
import {
  OverridesSubview,
  TransactionNamesSubview,
  TransfersSubview,
} from "./TransactionRuleSubviews";

type TransactionView =
  "transactions" | "categories" | "overrides" | "names" | "transfers";
type SortColumn = "date" | "moneyIn" | "moneyOut" | "fee";
type TransactionDialogName =
  | "split"
  | "history"
  | "description"
  | "name"
  | "category"
  | "revertDescription"
  | "revertCategory";

const providerName = (value: string) =>
  value.charAt(0).toUpperCase() + value.slice(1);
const displayDate = (value: string) => {
  const [year, month, day] = value.slice(0, 10).split("-").map(Number);
  return new Date(year, month - 1, day).toLocaleDateString("en-ZA", {
    day: "2-digit",
    month: "short",
    year: "numeric",
  });
};
const monthEnd = (value: string) => {
  const [year, month] = value.split("-").map(Number);
  const isCurrentMonth =
    year === new Date().getFullYear() && month === new Date().getMonth() + 1;
  const day = isCurrentMonth
    ? new Date().getDate()
    : new Date(year, month, 0).getDate();
  return `${value}-${String(day).padStart(2, "0")}`;
};
const optionalMoney = (value: number | null) =>
  value == null ? "-" : money(value);
const overrideTooltip = (field: string, changedAtUtc: string | null) =>
  changedAtUtc
    ? `${field} overridden on ${new Date(changedAtUtc).toLocaleString("en-ZA", { day: "2-digit", month: "short", year: "numeric", hour: "2-digit", minute: "2-digit", hour12: false })}. Click to view history.`
    : `${field} override predates history tracking. Click to view available history.`;

function sortTransactionRows(
  source: readonly Transaction[],
  column: SortColumn | null,
  direction: "ascending" | "descending",
) {
  const roots = source.filter((item) => item.parentTransactionId == null);
  const children = new Map<string, Transaction[]>();
  for (const item of source.filter(
    (candidate) => candidate.parentTransactionId != null,
  )) {
    const key = `${item.provider.toLowerCase()}:${item.parentTransactionId}`;
    const current = children.get(key) ?? [];
    current.push(item);
    children.set(key, current);
  }
  for (const group of children.values())
    group.sort((left, right) => left.id - right.id);
  const compareRoots = (left: Transaction, right: Transaction) => {
    const leftValue =
      column === "moneyIn"
        ? (left.moneyIn ?? 0)
        : column === "moneyOut"
          ? (left.moneyOut ?? 0)
          : column === "fee"
            ? (left.fee ?? 0)
            : Date.parse(left.date);
    const rightValue =
      column === "moneyIn"
        ? (right.moneyIn ?? 0)
        : column === "moneyOut"
          ? (right.moneyOut ?? 0)
          : column === "fee"
            ? (right.fee ?? 0)
            : Date.parse(right.date);
    if (leftValue !== rightValue)
      return direction === "ascending"
        ? leftValue - rightValue
        : rightValue - leftValue;
    if (column === "date")
      return (
        left.provider.localeCompare(right.provider) ||
        left.description.localeCompare(right.description)
      );
    return Date.parse(right.date) - Date.parse(left.date) || right.id - left.id;
  };
  const ordered = [...roots].sort(compareRoots);
  const result: Transaction[] = [];
  for (const root of ordered) {
    result.push(root);
    const group = children.get(`${root.provider.toLowerCase()}:${root.id}`);
    if (group) {
      result.push(...group);
      children.delete(`${root.provider.toLowerCase()}:${root.id}`);
    }
  }
  for (const group of children.values())
    result.push(
      ...group.sort(
        (left, right) =>
          Date.parse(left.date) - Date.parse(right.date) || left.id - right.id,
      ),
    );
  return result;
}

const transactionRowClass = (
  item: Transaction,
  rows: readonly Transaction[],
) => {
  const classes: string[] = [];
  if (item.isSplitParent) classes.push("split-parent-transaction");
  else if (item.parentTransactionId != null) {
    classes.push("split-child-transaction");
    const hasLaterChild = rows.some(
      (candidate) =>
        candidate.parentTransactionId === item.parentTransactionId &&
        candidate.provider.toLowerCase() === item.provider.toLowerCase() &&
        candidate.id > item.id,
    );
    if (!hasLaterChild) classes.push("split-last-child-transaction");
  }
  if (item.isMatchedInternalTransfer)
    classes.push(
      item.isMatchedCrossBankTransfer
        ? "matched-cross-bank-transfer"
        : "matched-internal-transfer",
    );
  return classes.join(" ");
};

const transactionDescriptionClass = (item: Transaction) =>
  `transaction-description-cell ${item.isSplitParent ? "split-parent-transaction-description" : item.parentTransactionId != null ? "split-child-transaction-description" : ""}`.trim();
const transferMatchTitle = (item: Transaction) =>
  item.isSplitParent
    ? "Original bank transaction; its split children are used in calculations."
    : item.parentTransactionId != null
      ? "Split child transaction used in calculations."
      : !item.isMatchedInternalTransfer
        ? undefined
        : item.isMatchedCrossBankTransfer
          ? "Matched cross-bank transfer"
          : "Matched inter-account transfer";

export function TransactionsPage() {
  const accounts = useApiData((signal) =>
    api.get<Account[]>("/api/financial-data/accounts", signal),
  );
  const categoryData = useApiData((signal) =>
    api.get<TransactionCategory[]>("/api/transaction-categories", signal),
  );
  const customCategoryData = useApiData((signal) =>
    api.get<CustomTransactionCategory[]>(
      "/api/transaction-categories/custom",
      signal,
    ),
  );
  const [filters, setFilters] = useState<TransactionFiltersState>(() =>
    createInitialTransactionFilters(),
  );
  const [filtersExpanded, setFiltersExpanded] = useState(false);
  const [activeView, setActiveView] = useState<TransactionView>("transactions");
  const [ruleCount, setRuleCount] = useState(0);
  const [sortColumn, setSortColumn] = useState<SortColumn | null>("date");
  const [sortDirection, setSortDirection] = useState<
    "ascending" | "descending"
  >("descending");
  const [actionTransaction, setActionTransaction] =
    useState<Transaction | null>(null);
  const [actionAnchor, setActionAnchor] = useState<HTMLButtonElement | null>(
    null,
  );
  const [dialog, setDialog] = useState<TransactionDialogName | null>(null);
  const filtersBootstrapped = useRef(false);
  const providers = useMemo(
    () => [...new Set(accounts.data?.map((account) => account.provider) ?? [])],
    [accounts.data],
  );
  const visibleAccounts = useMemo(
    () =>
      (accounts.data ?? []).filter(
        (account) =>
          !filters.providers.length ||
          filters.providers.includes(account.provider),
      ),
    [accounts.data, filters.providers.join("|")],
  );
  useEffect(() => {
    if (filtersBootstrapped.current || !accounts.data?.length) return;
    filtersBootstrapped.current = true;
    setFilters((current) => ({
      ...current,
      providers,
      accounts: accounts.data!.map(
        (account) => `${account.provider}:${account.accountNumber}`,
      ),
    }));
  }, [accounts.data, providers]);
  const fromDate =
    filters.month === "custom" ? filters.fromDate : `${filters.month}-01`;
  const toDate =
    filters.month === "custom" ? filters.toDate : monthEnd(filters.month);
  const transactions = useApiData(
    async (signal) => {
      if (!accounts.data?.length) return [];
      const selectedProviders = filters.providers.length
        ? providers.filter((provider) => filters.providers.includes(provider))
        : providers;
      const result = await api.post<TransactionQueryResult>(
        "/api/financial-data/transactions/query",
        {
          queries: selectedProviders
            .map((provider) => ({
              provider,
              accountNumbers: accounts
                .data!.filter(
                  (account) =>
                    account.provider === provider &&
                    (!filters.accounts.length ||
                      filters.accounts.includes(
                        `${account.provider}:${account.accountNumber}`,
                      )),
                )
                .map((account) => account.accountNumber),
            }))
            .filter((query) => query.accountNumbers.length)
            .map(({ provider, accountNumbers }) => ({
              provider,
              filter: {
                accountNumbers,
                fromDate: fromDate || null,
                toDate: toDate || null,
                description: filters.description.trim() || null,
                flow: filters.flow ? Number(filters.flow) : null,
                minimumAmount: filters.minAmount
                  ? Number(filters.minAmount)
                  : null,
                maximumAmount: filters.maxAmount
                  ? Number(filters.maxAmount)
                  : null,
                sort: { sortBy: 1, direction: 2 },
              },
            })),
        },
        signal,
      );
      return result.transactions;
    },
    [
      accounts.data,
      providers.join("|"),
      filters.providers.join("|"),
      filters.accounts.join("|"),
      filters.description,
      filters.flow,
      filters.minAmount,
      filters.maxAmount,
      fromDate,
      toDate,
    ],
  );
  const transactionCategoryOptions = useMemo(
    () =>
      [
        ...new Set(
          (transactions.data ?? [])
            .map((item) => item.category)
            .filter((category) => Boolean(category)),
        ),
      ].sort((left, right) => left.localeCompare(right)),
    [transactions.data],
  );
  useEffect(() => {
    const availableCategories = new Set(
      transactionCategoryOptions.map((category) => category.toLowerCase()),
    );
    setFilters((current) => {
      if (!current.categories.length) {
        return current;
      }

      const categories = current.categories.filter((category) =>
        availableCategories.has(category.toLowerCase()),
      );
      if (categories.length === current.categories.length) {
        return current;
      }

      return { ...current, categories };
    });
  }, [transactionCategoryOptions]);
  const closeDialog = () => {
    setDialog(null);
    setActionTransaction(null);
    setActionAnchor(null);
  };
  useEffect(() => {
    const close = () => closeDialog();
    document.addEventListener("transaction-dialog-close", close);
    return () =>
      document.removeEventListener("transaction-dialog-close", close);
  }, []);
  useEffect(() => {
    if (activeView !== "transactions") setFiltersExpanded(false);
  }, [activeView]);
  const updateRuleCount = useCallback(
    (count: number) => setRuleCount(count),
    [],
  );
  if (accounts.loading)
    return <LoadingView label="Loading transaction sources..." />;
  const error = accounts.error || transactions.error;
  const filteredRows = (transactions.data ?? []).filter((item) => {
    if (filters.providers.length && !filters.providers.includes(item.provider))
      return false;
    if (
      filters.accounts.length &&
      !filters.accounts.includes(`${item.provider}:${item.accountNumber}`)
    )
      return false;
    if (
      filters.categories.length &&
      !filters.categories.some(
        (category) => item.category.toLowerCase() === category.toLowerCase(),
      )
    )
      return false;
    if (
      filters.description &&
      !item.description
        .toLowerCase()
        .includes(filters.description.toLowerCase())
    )
      return false;
    if (filters.flow === "1" && (!item.moneyIn || item.moneyIn === 0))
      return false;
    if (
      filters.flow === "2" &&
      (!item.moneyOut || item.moneyOut === 0) &&
      (!item.fee || item.fee === 0)
    )
      return false;
    const amount = Math.abs(item.moneyIn ?? item.moneyOut ?? item.fee ?? 0);
    if (filters.minAmount && amount < Number(filters.minAmount)) return false;
    if (filters.maxAmount && amount > Number(filters.maxAmount)) return false;
    return true;
  });
  const rows = sortTransactionRows(filteredRows, sortColumn, sortDirection);
  const reportableRows = rows.filter(
    (item) => !item.isSplitParent && !item.isMatchedInternalTransfer,
  );
  const matchedSplitParentIds = new Set(
    rows
      .filter(
        (item) =>
          item.isMatchedInternalTransfer && item.parentTransactionId != null,
      )
      .map((item) => item.parentTransactionId),
  );
  const feeRows = rows.filter(
    (item) =>
      !item.parentTransactionId &&
      !item.isMatchedInternalTransfer &&
      !matchedSplitParentIds.has(item.id),
  );
  const transactionBalanceTotal =
    rows
      .filter((item) => item.balance != null)
      .sort((left, right) => Date.parse(right.date) - Date.parse(left.date))[0]
      ?.balance ?? null;
  const rangeLabel =
    fromDate || toDate
      ? `${fromDate ? displayDate(fromDate) : "Earliest"} - ${toDate ? displayDate(toDate) : "Latest"}`
      : "All imported dates";
  const selectedProviderCount = filters.providers.length || providers.length;
  const multipleProviders = selectedProviderCount > 1;
  const showBalanceColumn = filters.accounts.length === 1;
  const changeFilters = (next: TransactionFiltersState) => setFilters(next);
  const clearFilters = () => {
    setFilters({
      ...createInitialTransactionFilters(),
      providers,
      accounts: (accounts.data ?? []).map(
        (account) => `${account.provider}:${account.accountNumber}`,
      ),
    });
    setSortColumn("date");
    setSortDirection("descending");
  };
  const toggleSort = (column: SortColumn) => {
    if (sortColumn === column)
      setSortDirection((current) =>
        current === "ascending" ? "descending" : "ascending",
      );
    else {
      setSortColumn(column);
      setSortDirection("descending");
    }
  };
  const columnButton = (label: string, column: SortColumn) => (
    <button
      type="button"
      className={`table-sort-header${sortColumn === column ? " active" : ""}`}
      aria-label={`Sort transactions by ${column === "date" ? "date" : column === "moneyIn" ? "money in" : column === "moneyOut" ? "money out" : "fees"}`}
      onClick={() => toggleSort(column)}
    >
      <span>{label}</span>
      {sortColumn === column && (
        <svg viewBox="0 0 24 24" aria-hidden="true">
          <path
            d={
              sortDirection === "ascending"
                ? "M11 19V7.83l-4.88 4.88c-.39.39-1.03.39-1.42 0-.39-.39-.39-1.02 0-1.41l6.59-6.59c.39-.39 1.02-.39 1.41 0l6.59 6.59c.39.39 1.02.39 1.41 0 0 .39-.39 1.02-.78 1.41L13 7.83V19c0 .55-.45 1-1 1s-1-.45-1-1z"
                : "M11 5v11.17l-4.88-4.88c-.39-.39-1.03-.39-1.42 0-.39.39-1.02 1.02 0 1.41l6.59 6.59c.39.39 1.02.39 1.41 0l6.59-6.59c.39-.39 1.02-.39 1.41 0 .39.39.39 1.02 0 1.41L13 16.17V5c0-.55-.45-1-1-1s-1 .45-1 1z"
            }
          />
        </svg>
      )}
    </button>
  );
  const colWidths = (
    <colgroup>
      <col style={{ width: multipleProviders ? "7%" : "8%" }} />
      {multipleProviders && <col style={{ width: "8%" }} />}
      <col
        style={{
          width: multipleProviders ? "10%" : showBalanceColumn ? "13%" : "14%",
        }}
      />
      <col
        style={{
          width: multipleProviders
            ? showBalanceColumn
              ? "28%"
              : "31%"
            : showBalanceColumn
              ? "29%"
              : "32%",
        }}
      />
      <col
        style={{
          width: multipleProviders
            ? showBalanceColumn
              ? "15%"
              : "17%"
            : showBalanceColumn
              ? "14%"
              : "18%",
        }}
      />
      <col style={{ width: "8%" }} />
      <col
        style={{
          width: multipleProviders ? "8%" : showBalanceColumn ? "8%" : "9%",
        }}
      />
      <col
        style={{
          width: multipleProviders
            ? showBalanceColumn
              ? "5%"
              : "7%"
            : showBalanceColumn
              ? "6%"
              : "7%",
        }}
      />
      {showBalanceColumn && (
        <col style={{ width: multipleProviders ? "7%" : "10%" }} />
      )}
      <col style={{ width: "4%" }} />
    </colgroup>
  );
  return (
    <section className="insights-page">
      <div className="insights-header">
        <div className="reference-copy insights-copy">
          <p className="section-kicker">Transactions</p>
        </div>
      </div>
      <section className="insights-workspace-grid">
        <div
          className={`insight-panel insights-workspace-panel${activeView === "categories" ? " category-workspace-panel" : ""}`}
        >
          <div className="panel-heading transactions-heading">
            <div>
              <h2>
                {activeView === "transactions"
                  ? `${rows.length.toLocaleString()} transactions`
                  : activeView === "categories"
                    ? "Categories"
                    : activeView === "overrides"
                      ? `${ruleCount.toLocaleString()} future overrides`
                      : activeView === "names"
                        ? `${ruleCount.toLocaleString()} transaction names`
                        : "Transfer matching"}
              </h2>
              {(activeView === "transactions" ||
                activeView === "categories") && (
                <span className="insights-date-range">{rangeLabel}</span>
              )}
            </div>
            <div className="insights-actions">
              <div className="mud-button-group-root">
                <button
                  className={
                    activeView === "transactions" ? "active-view-button" : ""
                  }
                  type="button"
                  onClick={() => setActiveView("transactions")}
                >
                  Transactions
                </button>
                <button
                  className={
                    activeView === "categories" ? "active-view-button" : ""
                  }
                  type="button"
                  onClick={() => setActiveView("categories")}
                >
                  Categories
                </button>
                <button
                  className={
                    activeView === "overrides" ? "active-view-button" : ""
                  }
                  type="button"
                  onClick={() => setActiveView("overrides")}
                >
                  Overrides
                </button>
                <button
                  className={activeView === "names" ? "active-view-button" : ""}
                  type="button"
                  onClick={() => setActiveView("names")}
                >
                  Transaction names
                </button>
                <button
                  className={
                    activeView === "transfers" ? "active-view-button" : ""
                  }
                  type="button"
                  onClick={() => setActiveView("transfers")}
                >
                  Transfers
                </button>
              </div>
              {activeView === "transactions" && (
                <button
                  className="app-outline-button"
                  type="button"
                  onClick={() => setFiltersExpanded((open) => !open)}
                >
                  <TuneRounded fontSize="small" />
                  {filtersExpanded ? "Hide filters" : "Show filters"}
                </button>
              )}
            </div>
          </div>
          {filtersExpanded && (
            <div className="insights-filter-panel inline-filters">
              <TransactionFilters
                value={filters}
                accounts={visibleAccounts}
                providers={providers}
                transactionCategories={transactionCategoryOptions}
                onChange={changeFilters}
                onClear={clearFilters}
              />
            </div>
          )}
          {error && <ErrorNotice message={error} />}
          {activeView === "categories" && (
            <div className="category-month-filter">
              <label>
                Month
                <input
                  type="month"
                  value={
                    filters.month === "custom"
                      ? filters.fromDate.slice(0, 7)
                      : filters.month
                  }
                  onChange={(event) => {
                    const month = event.target.value;
                    setFilters({
                      ...filters,
                      month,
                      fromDate: `${month}-01`,
                      toDate: monthEnd(month),
                    });
                  }}
                />
              </label>
            </div>
          )}
          {activeView === "categories" ? (
            <CategoriesSubview fromDate={fromDate} toDate={toDate} />
          ) : activeView === "overrides" ? (
            <OverridesSubview onCount={updateRuleCount} />
          ) : activeView === "names" ? (
            <TransactionNamesSubview onCount={updateRuleCount} />
          ) : activeView === "transfers" ? (
            <TransfersSubview />
          ) : transactions.loading ? (
            <LoadingView label="Loading transactions..." />
          ) : (
            <div className="transactions-table-shell">
              <div className="transactions-table-header">
                <table className="insights-native-table">
                  {colWidths}
                  <thead>
                    <tr>
                      <th>{columnButton("Date", "date")}</th>
                      {multipleProviders && <th>Bank</th>}
                      <th>Account number</th>
                      <th>Description</th>
                      <th>Category</th>
                      <th className="numeric-cell">
                        {columnButton("In", "moneyIn")}
                      </th>
                      <th className="numeric-cell">
                        {columnButton("Out", "moneyOut")}
                      </th>
                      <th className="numeric-cell">
                        {columnButton("Fees", "fee")}
                      </th>
                      {showBalanceColumn && (
                        <th className="numeric-cell">Balance</th>
                      )}
                      <th
                        className="transaction-actions-cell"
                        aria-label="Actions"
                      />
                    </tr>
                  </thead>
                </table>
              </div>
              <div className="transactions-table-body">
                <table className="insights-native-table">
                  {colWidths}
                  <tbody>
                    {!rows.length ? (
                      <tr>
                        <td
                          colSpan={
                            (multipleProviders ? 9 : 8) +
                            (showBalanceColumn ? 1 : 0)
                          }
                          className="table-empty-cell"
                        >
                          No transactions match the current filters.
                        </td>
                      </tr>
                    ) : (
                      rows.map((item) => (
                        <tr
                          key={`${item.provider}-${item.id}`}
                          className={transactionRowClass(item, filteredRows)}
                          title={transferMatchTitle(item)}
                        >
                          <td>
                            {item.parentTransactionId
                              ? ""
                              : displayDate(item.date)}
                          </td>
                          {multipleProviders && (
                            <td>
                              {item.parentTransactionId
                                ? ""
                                : providerName(item.provider)}
                            </td>
                          )}
                          <td>
                            {item.parentTransactionId ? "" : item.accountNumber}
                          </td>
                          <td
                            className={`${transactionDescriptionClass(item)}${item.descriptionOverride || item.nameOverride ? " transaction-cell-has-pills" : ""}`}
                          >
                            <div className="transaction-description-display">
                              <span className="transaction-display-value">
                                {item.description}
                              </span>
                              {(item.descriptionOverride ||
                                item.nameOverride) && (
                                <div className="transaction-pill-row">
                                  {item.descriptionOverride && (
                                    <button
                                      type="button"
                                      className="transaction-description-override"
                                      title={overrideTooltip(
                                        "Description",
                                        item.descriptionOverrideChangedAtUtc,
                                      )}
                                      onClick={() => {
                                        setActionTransaction(item);
                                        setDialog("history");
                                      }}
                                    >
                                      Override
                                    </button>
                                  )}
                                  {item.nameOverride && (
                                    <span
                                      className="transaction-name-pill"
                                      title={`Transaction name: ${item.nameOverride}`}
                                    >
                                      {item.nameOverride}
                                    </span>
                                  )}
                                </div>
                              )}
                            </div>
                          </td>
                          <td
                            className={`transaction-category-cell${item.categoryOverride ? " transaction-cell-has-pills" : ""}`}
                          >
                            <div className="transaction-category-display">
                              <span className="transaction-display-value">
                                {item.category}
                              </span>
                              {item.categoryOverride && (
                                <div className="transaction-pill-row">
                                  <button
                                    type="button"
                                    className="transaction-description-override"
                                    title={overrideTooltip(
                                      "Category",
                                      item.categoryOverrideChangedAtUtc,
                                    )}
                                    onClick={() => {
                                      setActionTransaction(item);
                                      setDialog("history");
                                    }}
                                  >
                                    Override
                                  </button>
                                </div>
                              )}
                            </div>
                          </td>
                          <td className="numeric-cell">
                            {optionalMoney(item.moneyIn)}
                          </td>
                          <td className="numeric-cell">
                            {optionalMoney(item.moneyOut)}
                          </td>
                          <td className="numeric-cell">
                            {optionalMoney(item.fee)}
                          </td>
                          {showBalanceColumn && (
                            <td className="numeric-cell">
                              {optionalMoney(item.balance)}
                            </td>
                          )}
                          <td className="transaction-actions-cell">
                            <div className="transaction-row-actions">
                              <button
                                type="button"
                                className="transaction-actions-button"
                                aria-label="Transaction actions"
                                onClick={(event) => {
                                  const isOpen =
                                    actionTransaction?.id === item.id &&
                                    actionTransaction.provider ===
                                      item.provider;
                                  setActionTransaction(isOpen ? null : item);
                                  setActionAnchor(
                                    isOpen ? null : event.currentTarget,
                                  );
                                }}
                              >
                                ⋮
                              </button>
                              {actionTransaction?.id === item.id &&
                                actionTransaction.provider ===
                                  item.provider && (
                                  <TransactionActionMenu
                                    transaction={item}
                                    anchor={actionAnchor}
                                    onSelect={(selected) => {
                                      setActionAnchor(null);
                                      setDialog(selected);
                                    }}
                                  />
                                )}
                            </div>
                          </td>
                        </tr>
                      ))
                    )}
                  </tbody>
                </table>
              </div>
              <div className="transactions-table-footer">
                <table className="insights-native-table">
                  {colWidths}
                  <tfoot>
                    <tr>
                      <td colSpan={multipleProviders ? 5 : 4}>
                        <strong>Totals</strong>
                      </td>
                      <td className="numeric-cell">
                        <strong>
                          {money(
                            reportableRows.reduce(
                              (sum, item) => sum + (item.moneyIn ?? 0),
                              0,
                            ),
                          )}
                        </strong>
                      </td>
                      <td className="numeric-cell">
                        <strong>
                          {money(
                            reportableRows.reduce(
                              (sum, item) => sum + (item.moneyOut ?? 0),
                              0,
                            ),
                          )}
                        </strong>
                      </td>
                      <td className="numeric-cell">
                        <strong>
                          {money(
                            feeRows.reduce(
                              (sum, item) => sum + (item.fee ?? 0),
                              0,
                            ),
                          )}
                        </strong>
                      </td>
                      {showBalanceColumn && (
                        <td className="numeric-cell">
                          <strong>
                            {optionalMoney(transactionBalanceTotal)}
                          </strong>
                        </td>
                      )}
                      <td className="transaction-actions-cell" />
                    </tr>
                  </tfoot>
                </table>
              </div>
            </div>
          )}
        </div>
      </section>
      {dialog && actionTransaction && (
        <TransactionDialog
          dialog={dialog}
          transaction={actionTransaction}
          transactions={transactions.data ?? []}
          categories={categoryData.data ?? []}
          onClose={closeDialog}
          onSaved={() => {
            closeDialog();
            transactions.reload();
          }}
        />
      )}
    </section>
  );
}

function TransactionActionMenu({
  transaction,
  anchor,
  onSelect,
}: {
  readonly transaction: Transaction;
  readonly anchor: HTMLElement | null;
  readonly onSelect: (dialog: TransactionDialogName) => void;
}) {
  return (
    <FloatingPortal
      anchor={anchor}
      className="transaction-actions-list transaction-actions-list-floating"
      estimatedHeight={284}
      width={210}
      role="listbox"
    >
      <button type="button" onClick={() => onSelect("split")}>
        <CallSplitRounded fontSize="small" />
        {transaction.parentTransactionId || transaction.isSplitParent
          ? "Manage split"
          : "Split transaction"}
      </button>
      <button type="button" onClick={() => onSelect("history")}>
        <HistoryRounded fontSize="small" />
        Override history
      </button>
      <button type="button" onClick={() => onSelect("description")}>
        <EditRounded fontSize="small" />
        Edit description
      </button>
      <button type="button" onClick={() => onSelect("name")}>
        <LabelRounded fontSize="small" />
        {transaction.nameOverride
          ? "Edit transaction name"
          : "Name transaction"}
      </button>
      {transaction.descriptionOverride && (
        <button type="button" onClick={() => onSelect("revertDescription")}>
          <RestoreRounded fontSize="small" />
          Revert description
        </button>
      )}
      <button type="button" onClick={() => onSelect("category")}>
        <EditRounded fontSize="small" />
        Edit category
      </button>
      {transaction.categoryOverride && (
        <button type="button" onClick={() => onSelect("revertCategory")}>
          <RestoreRounded fontSize="small" />
          Revert category
        </button>
      )}
    </FloatingPortal>
  );
}

export function TransactionDialog({
  dialog,
  transaction,
  transactions,
  categories,
  onClose,
  onSaved,
}: {
  readonly dialog:
    | "split"
    | "history"
    | "description"
    | "name"
    | "category"
    | "revertDescription"
    | "revertCategory";
  readonly transaction: Transaction;
  readonly transactions: readonly Transaction[];
  readonly categories: readonly TransactionCategory[];
  readonly onClose: () => void;
  readonly onSaved: () => void;
}) {
  if (dialog === "split")
    return (
      <SplitDialog
        transaction={transaction}
        transactions={transactions}
        categories={categories}
        onClose={onClose}
        onSaved={onSaved}
      />
    );
  if (dialog === "history")
    return <HistoryDialog transaction={transaction} onClose={onClose} />;
  if (dialog === "description")
    return (
      <DescriptionDialog
        transaction={transaction}
        onClose={onClose}
        onSaved={onSaved}
      />
    );
  if (dialog === "name")
    return (
      <TransactionNameDialog
        transaction={transaction}
        onClose={onClose}
        onSaved={onSaved}
      />
    );
  if (dialog === "category")
    return (
      <CategoryDialog
        transaction={transaction}
        categories={categories}
        onClose={onClose}
        onSaved={onSaved}
      />
    );
  return (
    <RevertOverrideDialog
      transaction={transaction}
      field={dialog === "revertDescription" ? "description" : "category"}
      onClose={onClose}
      onSaved={onSaved}
    />
  );
}
function ModalShell({
  title,
  subtitle,
  closeLabel,
  className = "transaction-category-override-modal",
  onClose,
  children,
}: {
  readonly title: string;
  readonly subtitle?: string;
  readonly closeLabel: string;
  readonly className?: string;
  readonly onClose: () => void;
  readonly children: React.ReactNode;
}) {
  return (
    <div className="savings-modal-backdrop">
      <section
        className={`savings-target-modal ${className}`}
        role="dialog"
        aria-modal="true"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="modal-header">
          <div>
            {subtitle && <span>{subtitle}</span>}
            <h3>{title}</h3>
          </div>
          <button type="button" aria-label={closeLabel} onClick={onClose}>
            <CloseRounded fontSize="small" />
          </button>
        </div>
        {children}
      </section>
    </div>
  );
}
function DescriptionDialog({
  transaction,
  onClose,
  onSaved,
}: {
  readonly transaction: Transaction;
  readonly onClose: () => void;
  readonly onSaved: () => void;
}) {
  const [description, setDescription] = useState(
    transaction.descriptionOverride ?? transaction.description,
  );
  const [apply, setApply] = useState(false);
  const [saving, setSaving] = useState(false);
  return (
    <ModalShell
      title="Change transaction description"
      subtitle={providerName(transaction.provider)}
      closeLabel="Close transaction description dialog"
      onClose={onClose}
    >
      <div className="transaction-category-override-summary">
        <div>
          <span>Current description</span>
          <strong>{transaction.description}</strong>
        </div>
        <div>
          <span>Category</span>
          <strong>{transaction.category}</strong>
        </div>
        {transaction.descriptionOverride && (
          <div>
            <span>Original description</span>
            <strong>{transaction.originalDescription}</strong>
          </div>
        )}
      </div>
      <div className="transaction-category-modal-field">
        <label htmlFor="transaction-description-override">
          New description
        </label>
        <textarea
          id="transaction-description-override"
          className="transaction-dialog-textarea"
          value={description}
          onChange={(event) => setDescription(event.target.value)}
        />
      </div>
      <div className="transaction-category-scope-options">
        <label>
          <input
            type="checkbox"
            checked={apply}
            onChange={(event) => setApply(event.target.checked)}
          />
          <span>
            <strong>Apply to all transactions</strong>
            <small>
              Update existing transactions with the same description and
              category.
            </small>
          </span>
        </label>
      </div>
      <div className="modal-actions">
        <button type="button" onClick={onClose}>
          Cancel
        </button>
        <button
          type="button"
          disabled={!description.trim() || saving}
          onClick={async () => {
            setSaving(true);
            try {
              await api.put(
                `/api/financial-data/providers/${encodeURIComponent(transaction.provider)}/transactions/${transaction.id}/description-override`,
                {
                  description: description.trim(),
                  applyToMatchingTransactions: apply,
                },
              );
              onSaved();
            } finally {
              setSaving(false);
            }
          }}
        >
          {saving ? "Saving..." : "Save description"}
        </button>
      </div>
    </ModalShell>
  );
}
function TransactionNameDialog({
  transaction,
  onClose,
  onSaved,
}: {
  readonly transaction: Transaction;
  readonly onClose: () => void;
  readonly onSaved: () => void;
}) {
  const [name, setName] = useState(transaction.nameOverride ?? "");
  const [all, setAll] = useState(false);
  const [future, setFuture] = useState(false);
  const [saving, setSaving] = useState(false);
  return (
    <ModalShell
      title={
        transaction.nameOverride ? "Edit transaction name" : "Name transaction"
      }
      subtitle={providerName(transaction.provider)}
      closeLabel="Close transaction name dialog"
      onClose={onClose}
    >
      <div className="transaction-category-override-summary">
        <div>
          <span>Description</span>
          <strong>{transaction.originalDescription}</strong>
        </div>
        <div>
          <span>Category</span>
          <strong>{transaction.category}</strong>
        </div>
      </div>
      <div className="transaction-category-modal-field">
        <label htmlFor="transaction-name-override">Transaction name</label>
        <input
          id="transaction-name-override"
          className="transaction-dialog-input"
          value={name}
          onChange={(event) => setName(event.target.value)}
        />
      </div>
      <div className="transaction-category-scope-options">
        <label>
          <input
            type="checkbox"
            checked={all}
            onChange={(event) => setAll(event.target.checked)}
          />
          <span>
            <strong>
              Apply to all existing transactions with this description
            </strong>
            <small>Rename matching transactions already imported.</small>
          </span>
        </label>
        <label>
          <input
            type="checkbox"
            checked={future}
            onChange={(event) => setFuture(event.target.checked)}
          />
          <span>
            <strong>Apply to future transactions</strong>
            <small>
              Automatically name future transactions with this description.
            </small>
          </span>
        </label>
      </div>
      <div className="modal-actions">
        <button type="button" onClick={onClose}>
          Cancel
        </button>
        <button
          type="button"
          disabled={!name.trim() || saving}
          onClick={async () => {
            setSaving(true);
            try {
              await api.put(
                `/api/financial-data/providers/${encodeURIComponent(transaction.provider)}/transactions/${transaction.id}/name`,
                {
                  name: name.trim(),
                  applyToMatchingTransactions: all,
                  applyToFutureTransactions: future,
                },
              );
              onSaved();
            } finally {
              setSaving(false);
            }
          }}
        >
          {saving ? "Saving..." : "Save name"}
        </button>
      </div>
    </ModalShell>
  );
}
function CategoryDialog({
  transaction,
  categories,
  onClose,
  onSaved,
}: {
  readonly transaction: Transaction;
  readonly categories: readonly TransactionCategory[];
  readonly onClose: () => void;
  readonly onSaved: () => void;
}) {
  const [category, setCategory] = useState(
    transaction.categoryOverride ?? transaction.category,
  );
  const [all, setAll] = useState(false);
  const [future, setFuture] = useState(false);
  const [saving, setSaving] = useState(false);
  const options = [
    ...new Set([transaction.category, ...categories.map((item) => item.name)]),
  ].filter(Boolean);
  return (
    <ModalShell
      title="Change transaction category"
      subtitle={providerName(transaction.provider)}
      closeLabel="Close transaction category dialog"
      onClose={onClose}
    >
      <div className="transaction-category-override-summary">
        <div>
          <span>Description</span>
          <strong>{transaction.description}</strong>
        </div>
        <div>
          <span>Current category</span>
          <strong>{transaction.category}</strong>
        </div>
      </div>
      <div className="transaction-category-modal-field">
        <label>New category</label>
        <div className="transaction-category-modal-picker transaction-category-modal-picker-full">
          <SearchableDropdown
            ariaLabel="Transaction category"
            className="transaction-category-select"
            triggerClassName="transaction-category-trigger"
            menuClassName="transaction-category-panel transaction-category-panel-floating"
            searchPlaceholder="Search categories"
            emptyLabel="No categories found."
            value={category}
            options={options.map((item) => ({ value: item, label: item }))}
            onChange={setCategory}
            width={360}
            align="start"
          />
        </div>
      </div>
      <div className="transaction-category-scope-options">
        <label>
          <input
            type="checkbox"
            checked={all}
            onChange={(event) => setAll(event.target.checked)}
          />
          <span>
            <strong>Apply to all transactions</strong>
            <small>Update matching existing transactions.</small>
          </span>
        </label>
        <label>
          <input
            type="checkbox"
            checked={future}
            onChange={(event) => setFuture(event.target.checked)}
          />
          <span>
            <strong>Apply to future transactions</strong>
            <small>
              Automatically update matching transactions after future imports.
            </small>
          </span>
        </label>
      </div>
      <div className="modal-actions">
        <button type="button" onClick={onClose}>
          Cancel
        </button>
        <button
          type="button"
          disabled={!category.trim() || saving}
          onClick={async () => {
            setSaving(true);
            try {
              await api.put(
                `/api/financial-data/providers/${encodeURIComponent(transaction.provider)}/transactions/${transaction.id}/category-override`,
                {
                  category,
                  applyToMatchingTransactions: all,
                  applyToFutureTransactions: future,
                },
              );
              onSaved();
            } finally {
              setSaving(false);
            }
          }}
        >
          {saving ? "Saving..." : "Save category"}
        </button>
      </div>
    </ModalShell>
  );
}
function HistoryDialog({
  transaction,
  onClose,
}: {
  readonly transaction: Transaction;
  readonly onClose: () => void;
}) {
  const history = useApiData(
    (signal) =>
      api.get<
        Array<{
          changedAtUtc: string;
          field: string;
          originalValue: string;
          newValue: string;
        }>
      >(
        `/api/financial-data/providers/${encodeURIComponent(transaction.provider)}/transactions/${transaction.id}/override-history`,
        signal,
      ),
    [transaction.id, transaction.provider],
  );
  return (
    <ModalShell
      title="Override history"
      subtitle={`${providerName(transaction.provider)} · ${displayDate(transaction.date)}`}
      className="compact-budget-dialog transaction-override-history-dialog"
      closeLabel="Close override history"
      onClose={onClose}
    >
      <div className="transaction-override-history-summary">
        <span>Transaction</span>
        <strong>{transaction.description}</strong>
      </div>
      <div className="transaction-override-history-body">
        {history.loading ? (
          <div className="transaction-override-history-state">
            <span>Loading override history...</span>
          </div>
        ) : history.data?.length ? (
          <div className="transaction-override-history-list">
            {history.data.map((entry) => (
              <article
                className="transaction-override-history-item"
                key={`${entry.changedAtUtc}-${entry.field}`}
              >
                <div className="transaction-override-history-heading">
                  <strong>{entry.field}</strong>
                  <time dateTime={entry.changedAtUtc}>
                    {new Date(entry.changedAtUtc).toLocaleDateString("en-ZA", {
                      day: "2-digit",
                      month: "short",
                      year: "numeric",
                      hour: "2-digit",
                      minute: "2-digit",
                      hour12: false,
                    })}
                  </time>
                </div>
                <div className="transaction-override-history-change">
                  <span>{entry.originalValue}</span>
                  <ArrowForwardRounded fontSize="small" />
                  <strong>{entry.newValue}</strong>
                </div>
              </article>
            ))}
          </div>
        ) : (
          <div className="transaction-override-history-state">
            <strong>No recorded history</strong>
            <span>
              This override was created before history tracking was introduced.
            </span>
          </div>
        )}
      </div>
      <div className="modal-actions">
        <button type="button" onClick={onClose}>
          Close
        </button>
      </div>
    </ModalShell>
  );
}
function RevertOverrideDialog({
  transaction,
  field,
  onClose,
  onSaved,
}: {
  readonly transaction: Transaction;
  readonly field: "description" | "category";
  readonly onClose: () => void;
  readonly onSaved: () => void;
}) {
  const [apply, setApply] = useState(false);
  const [saving, setSaving] = useState(false);
  const label = field === "description" ? "description" : "category";
  return (
    <ModalShell
      title={`Revert transaction ${label}`}
      subtitle={providerName(transaction.provider)}
      closeLabel={`Close ${label} revert dialog`}
      onClose={onClose}
    >
      <div className="transaction-category-override-summary">
        {field === "category" ? (
          <>
            <div>
              <span>Current category</span>
              <strong>{transaction.category}</strong>
            </div>
            <div>
              <span>Original category</span>
              <strong>{transaction.originalCategory}</strong>
            </div>
            <div>
              <span>Description</span>
              <strong>{transaction.description}</strong>
            </div>
          </>
        ) : (
          <>
            <div>
              <span>Current description</span>
              <strong>{transaction.description}</strong>
            </div>
            <div>
              <span>Original description</span>
              <strong>{transaction.originalDescription}</strong>
            </div>
            <div>
              <span>Category</span>
              <strong>{transaction.category}</strong>
            </div>
          </>
        )}
      </div>
      <div className="transaction-category-scope-options">
        <label>
          <input
            type="checkbox"
            checked={apply}
            onChange={(event) => setApply(event.target.checked)}
          />
          <span>
            <strong>Apply to all transactions</strong>
            <small>Revert matching existing transactions.</small>
          </span>
        </label>
      </div>
      <div className="modal-actions">
        <button type="button" onClick={onClose}>
          Cancel
        </button>
        <button
          type="button"
          disabled={saving}
          onClick={async () => {
            setSaving(true);
            try {
              const path = `/api/financial-data/providers/${encodeURIComponent(transaction.provider)}/transactions/${transaction.id}/${field}-override?applyToMatchingTransactions=${apply}`;
              await api.delete(path);
              onSaved();
            } finally {
              setSaving(false);
            }
          }}
        >
          {saving ? "Reverting..." : `Revert ${label}`}
        </button>
      </div>
    </ModalShell>
  );
}
function SplitDialog({
  transaction,
  transactions,
  categories,
  onClose,
  onSaved,
}: {
  readonly transaction: Transaction;
  readonly transactions: readonly Transaction[];
  readonly categories: readonly TransactionCategory[];
  readonly onClose: () => void;
  readonly onSaved: () => void;
}) {
  const parent = transaction.parentTransactionId
    ? (transactions.find(
        (item) =>
          item.id === transaction.parentTransactionId &&
          item.provider.toLowerCase() === transaction.provider.toLowerCase(),
      ) ?? transaction)
    : transaction;
  const amount = Math.abs(parent.moneyOut ?? parent.moneyIn ?? 0);
  const firstSplitAmount = Math.floor((amount / 2) * 100) / 100;
  const existingChildren = transactions
    .filter(
      (item) =>
        item.parentTransactionId === parent.id &&
        item.provider.toLowerCase() === parent.provider.toLowerCase(),
    )
    .sort((left, right) => left.id - right.id);
  const [children, setChildren] = useState(() =>
    existingChildren.length
      ? existingChildren.map((item) => ({
          description: item.description,
          amount: Math.abs(item.moneyOut ?? item.moneyIn ?? 0),
          category: item.category,
        }))
      : [
          {
            description: parent.description,
            amount: firstSplitAmount,
            category: parent.category,
          },
          {
            description: parent.description,
            amount: Number((amount - firstSplitAmount).toFixed(2)),
            category: parent.category,
          },
        ],
  );
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const isExistingSplit = parent.isSplitParent || existingChildren.length > 0;
  const categoryOptions = [
    ...new Set([parent.category, ...categories.map((item) => item.name)]),
  ].filter(Boolean);
  const total = children.reduce(
    (sum, item) => sum + Number(item.amount || 0),
    0,
  );
  const balanced = Math.abs(total - amount) < 0.005;
  const validateChildren = () => {
    if (amount < 0.02) {
      setError(
        "This transaction is too small to split into two positive amounts.",
      );
      return false;
    }
    if (children.length < 2) {
      setError("Add at least two child transactions.");
      return false;
    }
    if (
      children.some(
        (child) =>
          !child.description.trim() ||
          !child.category.trim() ||
          !Number.isFinite(Number(child.amount)) ||
          Number(child.amount) <= 0,
      )
    ) {
      setError("Each child needs a description, category and positive amount.");
      return false;
    }
    if (!balanced) {
      setError(`Child amounts must total ${money(amount)} exactly.`);
      return false;
    }
    return true;
  };
  return (
    <div className="savings-modal-backdrop">
      <section
        className="savings-target-modal transaction-split-modal"
        role="dialog"
        aria-modal="true"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="transaction-split-header">
          <div className="modal-header">
            <div>
              <h3>
                {isExistingSplit
                  ? "Manage transaction split"
                  : "Split transaction"}
              </h3>
              <span>
                {providerName(parent.provider)} · {displayDate(parent.date)}
              </span>
            </div>
            <button
              type="button"
              onClick={onClose}
              aria-label="Close transaction split dialog"
            >
              <CloseRounded fontSize="small" />
            </button>
          </div>
          <div className="transaction-split-parent-summary">
            <div className="transaction-split-parent-description">
              <span>Parent description</span>
              <strong title={parent.originalDescription}>
                {parent.originalDescription}
              </strong>
            </div>
            <div>
              <span>Parent category</span>
              <strong title={parent.category}>{parent.category}</strong>
            </div>
            <div>
              <span>Parent amount</span>
              <strong>{money(amount)}</strong>
            </div>
          </div>
        </div>
        <div className="transaction-split-body">
          <div className="transaction-split-alert">
            The original bank record stays visible. Budgets, reports and
            insights use the children while this split is active.
          </div>
          {error && (
            <div className="transaction-split-alert error">{error}</div>
          )}
          <div className="transaction-split-list">
            {children.map((child, index) => (
              <div className="transaction-split-child" key={index}>
                <div className="transaction-split-child-heading">
                  <strong>Child {index + 1}</strong>
                  <button
                    type="button"
                    disabled={children.length <= 2 || saving}
                    onClick={() =>
                      setChildren((current) =>
                        current.filter((_, childIndex) => childIndex !== index),
                      )
                    }
                    aria-label={`Remove split child ${index + 1}`}
                  >
                    <DeleteOutlineRounded fontSize="small" />
                  </button>
                </div>
                <label className="transaction-split-description-field">
                  <span>Description</span>
                  <input
                    value={child.description}
                    maxLength={500}
                    onChange={(event) =>
                      setChildren((current) =>
                        current.map((item, childIndex) =>
                          childIndex === index
                            ? { ...item, description: event.target.value }
                            : item,
                        ),
                      )
                    }
                  />
                </label>
                <div className="transaction-split-child-fields">
                  <label className="transaction-split-field">
                    <span>Amount</span>
                    <input
                      type="number"
                      min="0.01"
                      step="0.01"
                      value={child.amount}
                      onChange={(event) => {
                        const nextAmount = Number(event.target.value);
                        setChildren((current) => {
                          const updated = current.map((item, childIndex) =>
                            childIndex === index
                              ? {
                                  ...item,
                                  amount: Number.isFinite(nextAmount)
                                    ? nextAmount
                                    : 0,
                                }
                              : item,
                          );
                          if (
                            updated.length === 2 &&
                            Number.isFinite(nextAmount) &&
                            nextAmount >= 0.01 &&
                            nextAmount <= amount - 0.01
                          ) {
                            const otherIndex = index === 0 ? 1 : 0;
                            updated[otherIndex] = {
                              ...updated[otherIndex],
                              amount: Number((amount - nextAmount).toFixed(2)),
                            };
                          }
                          return updated;
                        });
                      }}
                    />
                  </label>
                  <div className="transaction-split-category-select">
                    <SearchableDropdown
                      ariaLabel={`Category for child ${index + 1}`}
                      className="transaction-category-select"
                      triggerClassName="transaction-category-trigger"
                      menuClassName="transaction-category-panel transaction-category-panel-floating"
                      searchPlaceholder="Search categories"
                      emptyLabel="No categories found."
                      value={child.category}
                      options={categoryOptions.map((item) => ({
                        value: item,
                        label: item,
                      }))}
                      onChange={(item) =>
                        setChildren((current) =>
                          current.map((value, childIndex) =>
                            childIndex === index
                              ? { ...value, category: item }
                              : value,
                          ),
                        )
                      }
                      width={360}
                      align="start"
                    />
                    <span className="transaction-split-category-label">
                      Category
                    </span>
                  </div>
                </div>
              </div>
            ))}
          </div>
        </div>
        <div className="transaction-split-add-row">
          <button
            type="button"
            className="transaction-split-add"
            disabled={saving}
            onClick={() =>
              setChildren((current) => [
                ...current,
                {
                  description: parent.description,
                  amount: 0,
                  category: parent.category,
                },
              ])
            }
          >
            <AddRounded fontSize="small" />
            Add child
          </button>
        </div>
        <div className="transaction-split-footer">
          <div
            className={`transaction-split-total${balanced ? " balanced" : ""}`}
          >
            <span>Children total</span>
            <strong>
              {money(total)} / {money(amount)}
            </strong>
            <small>
              {balanced
                ? "Balanced"
                : total < amount
                  ? `${money(amount - total)} remaining`
                  : `${money(total - amount)} over`}
            </small>
          </div>
          <div className="modal-actions">
            {isExistingSplit && (
              <button
                type="button"
                className="transaction-danger-action"
                disabled={saving}
                onClick={async () => {
                  setSaving(true);
                  setError(null);
                  try {
                    await api.delete(
                      `/api/financial-data/providers/${encodeURIComponent(parent.provider)}/transactions/${parent.id}/split`,
                    );
                    onSaved();
                  } catch (cause) {
                    setError(
                      cause instanceof Error
                        ? cause.message
                        : "Unable to revert split.",
                    );
                    setSaving(false);
                  }
                }}
              >
                Revert split
              </button>
            )}
            <button type="button" onClick={onClose} disabled={saving}>
              Cancel
            </button>
            <button
              type="button"
              disabled={!balanced || saving}
              onClick={async () => {
                if (!validateChildren()) {
                  return;
                }
                setSaving(true);
                setError(null);
                try {
                  await api.put(
                    `/api/financial-data/providers/${encodeURIComponent(parent.provider)}/transactions/${parent.id}/split`,
                    {
                      children: children.map((child) => ({
                        description: child.description.trim(),
                        amount: child.amount,
                        category: child.category.trim(),
                      })),
                    },
                  );
                  onSaved();
                } catch (cause) {
                  setError(
                    cause instanceof Error
                      ? cause.message
                      : "Unable to save split.",
                  );
                  setSaving(false);
                }
              }}
            >
              {saving ? "Saving..." : "Save split"}
            </button>
          </div>
        </div>
      </section>
    </div>
  );
}
