import type { UploadMode } from './UploadMode';

export interface UploadFeatureState {
  name: string;
  enabled: boolean;
}

const retentionFlags: Record<UploadMode, string> = {
  statements: 'PersistBankStatementDocuments',
  transactions: 'PersistTransactionImportDocuments',
  payslips: 'PersistPaySlipDocuments',
  benefits: 'PersistBenefitStatementDocuments',
};

export function uploadRetentionState(mode: UploadMode, states?: readonly UploadFeatureState[]): boolean | undefined {
  const flag = states?.find((state) => state?.name === retentionFlags[mode]);
  return typeof flag?.enabled === 'boolean' ? flag.enabled : undefined;
}
