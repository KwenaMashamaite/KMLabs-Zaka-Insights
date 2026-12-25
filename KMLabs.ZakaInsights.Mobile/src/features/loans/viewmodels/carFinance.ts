import type { CarFinanceAccount, CarFinanceStatement, CarFinanceTransaction } from '../models/CarFinance';
import { uploadProviders } from '../../uploads/models/uploadOptions';
import { visibleCardSuffix } from './loanCreditHealth';

const id = (value: unknown): value is number => typeof value === 'number' && Number.isSafeInteger(value) && value > 0;
const finite = (value: unknown): value is number => typeof value === 'number' && Number.isFinite(value);
const date = (value: unknown): value is string => typeof value === 'string' && Number.isFinite(Date.parse(value));
const text = (value: unknown): value is string => typeof value === 'string' && value.trim().length > 0;

function isStatement(value: unknown): value is CarFinanceStatement {
  const s = value as CarFinanceStatement | null;
  return !!s && id(s.id) && id(s.accountId) && (s.documentId == null || id(s.documentId))
    && text(s.vehicleDescription) && (s.registrationNumber == null || typeof s.registrationNumber === 'string')
    && text(s.frequency)
    && [s.statementDate, s.periodStart, s.periodEnd, s.commencedOn, s.expiryDate, s.instalmentDueDate].every(date)
    && Date.parse(s.periodEnd) >= Date.parse(s.periodStart)
    && Number.isInteger(s.originalTermMonths) && s.originalTermMonths >= 0
    && Number.isInteger(s.remainingInstalments) && s.remainingInstalments >= 0
    && [s.originalCapital, s.outstandingCapital, s.actualContractBalance, s.instalmentAmount, s.balloonResidual,
      s.advanceAmount, s.arrearAmount, s.instalmentDueAmount, s.amountDue, s.paymentsReceived,
      s.interest, s.fees, s.openingBalance].every(finite);
}

export function readCarFinanceAccounts(value: unknown): CarFinanceAccount[] {
  if (!Array.isArray(value) || !value.every((a): a is CarFinanceAccount => !!a && id(a.id) && text(a.provider)
    && typeof a.maskedAccountNumber === 'string' && isStatement(a.latestStatement) && a.latestStatement.accountId === a.id)
    || new Set(value.map((a) => a.id)).size !== value.length) {
    throw new Error('Car finance agreements were not returned.');
  }
  return value;
}

export function readCarFinanceStatements(value: unknown, accountId: number): CarFinanceStatement[] {
  if (!Array.isArray(value) || !value.every((s) => isStatement(s) && s.accountId === accountId)
    || new Set(value.map((s) => s.id)).size !== value.length) {
    throw new Error('Car finance statements were not returned.');
  }
  return [...value].sort((a, b) => Date.parse(b.periodEnd) - Date.parse(a.periodEnd) || b.id - a.id);
}

export function readCarFinanceTransactions(value: unknown): CarFinanceTransaction[] {
  if (!Array.isArray(value) || !value.every((t): t is CarFinanceTransaction => !!t && id(t.id)
    && Number.isInteger(t.sequence) && t.sequence >= 0 && date(t.date) && text(t.description)
    && finite(t.amount) && t.amount >= 0 && finite(t.balance) && typeof t.isCredit === 'boolean')
    || new Set(value.map((t) => t.id)).size !== value.length) {
    throw new Error('Car finance transactions were not returned.');
  }
  return [...value].sort((a, b) => a.sequence - b.sequence);
}

export const financeProviderName = (provider: string) =>
  uploadProviders.carFinance.find((p) => p.id.toLowerCase() === provider.toLowerCase())?.name ?? provider;

export const financeAccountLabel = (account: CarFinanceAccount) =>
  [account.latestStatement.vehicleDescription, visibleCardSuffix(account.maskedAccountNumber)].join(' · ');

export const financeMoney = (value: number) => new Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' }).format(value);
export const financePercent = (value: number) => new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 1 }).format(value) + '%';
export const financeDate = (value: string) => new Intl.DateTimeFormat('en-ZA', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' }).format(new Date(value));
export const financeMonth = (value: string, withYear = false) => new Intl.DateTimeFormat('en-ZA', { month: 'long', ...(withYear ? { year: 'numeric' } : {}), timeZone: 'UTC' }).format(new Date(value));

export function capitalProgress(statement: CarFinanceStatement) {
  const amount = statement.originalCapital - statement.outstandingCapital;
  return { amount, percent: statement.originalCapital > 0 ? amount / statement.originalCapital * 100 : undefined };
}

export function paymentBreakdown(statement: CarFinanceStatement) {
  const capital = statement.openingBalance - statement.outstandingCapital;
  const allocated = capital + statement.interest + statement.fees;
  const reconciled = statement.paymentsReceived > 0 && capital >= 0 && statement.interest >= 0 && statement.fees >= 0
    && Math.abs(allocated - statement.paymentsReceived) < 0.011;
  return { capital, reconciled, percent: reconciled ? capital / statement.paymentsReceived * 100 : undefined };
}

export function daysUntil(value: string, now = new Date()): number {
  const today = Date.UTC(now.getFullYear(), now.getMonth(), now.getDate());
  const due = Date.parse(value.slice(0, 10));
  return Math.round((due - today) / 86400000);
}

/** Only future, positive instalments are upcoming; historical statements cannot establish present arrears. */
export function upcomingFinance(accounts: readonly CarFinanceAccount[], now = new Date()) {
  return accounts.filter(({ latestStatement: s }) => s.outstandingCapital > 0 && s.instalmentDueAmount > 0
    && daysUntil(s.instalmentDueDate, now) >= 0).sort((a, b) =>
    Date.parse(a.latestStatement.instalmentDueDate) - Date.parse(b.latestStatement.instalmentDueDate));
}

export function financeHistory(statements: readonly CarFinanceStatement[]) {
  return [...statements].sort((a, b) => Date.parse(a.periodEnd) - Date.parse(b.periodEnd) || a.id - b.id);
}
