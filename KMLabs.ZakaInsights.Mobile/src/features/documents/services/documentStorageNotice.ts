import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import type { UploadMode } from '../../uploads/models/UploadMode';
import type { LibraryDocumentGroup } from '../models/LibraryDocument';

const storageFeatures = {
  payslips: 'PersistPaySlipDocuments',
  statements: 'PersistBankStatementDocuments',
  transactions: 'PersistTransactionImportDocuments',
  benefits: 'PersistBenefitStatementDocuments',
  carFinance: 'PersistCarFinanceStatementDocuments',
  budgets: 'PersistBudgetReportDocuments',
} as const satisfies Record<UploadMode | LibraryDocumentGroup, string>;

type DocumentStorageKind = keyof typeof storageFeatures;

export async function loadDocumentStorageFeatures(http: Pick<ApiHttpClient, 'request'>, signal: AbortSignal): Promise<readonly unknown[]> {
  const response = await http.request('/api/features', 'GET', undefined, signal);
  if (!response.ok) throw new Error('Document storage settings could not be checked.');
  const result = JSON.parse(response.body.replace(/^\uFEFF/, ''));
  if (result?.success !== true || !Array.isArray(result.data)) throw new Error('Document storage settings were not returned.');
  return result.data;
}

export function documentStorageNotice(kind: DocumentStorageKind, features?: readonly unknown[], unavailable = false) {
  if (unavailable || !features) return undefined;
  const name = storageFeatures[kind];
  const matches = features.filter((feature): feature is { name: string; enabled: unknown } =>
    typeof feature === 'object' && feature !== null && 'name' in feature && feature.name === name);
  if (matches.length !== 1 || matches[0].enabled !== false) return undefined;

  return {
    title: 'Document storage is disabled by your administrator.',
    message: kind === 'budgets'
      ? 'Reports aren’t saved after generation. You can still download them.'
      : 'Files will be discarded after processing.',
  };
}

/** Library guidance also explains that previously saved PDFs remain available. */
export function libraryStorageNotice(kind: LibraryDocumentGroup, features?: readonly unknown[], unavailable = false) {
  const notice = documentStorageNotice(kind, features, unavailable);
  if (!notice) return undefined;
  if (kind === 'budgets') return notice;
  const type = kind === 'payslips' ? 'payslips' : kind === 'carFinance' ? 'car finance statements' : 'statements';
  return {
    title: `New ${type} won’t be saved`,
    message: `Your administrator has turned off storage for ${type}. New files are discarded after processing. You can still open previously saved PDFs.`,
  };
}
