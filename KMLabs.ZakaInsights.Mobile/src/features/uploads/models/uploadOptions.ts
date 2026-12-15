import type { UploadMode } from './UploadMode';
import type { UploadProviderOption } from './UploadProviderOption';

export const uploadProviders: Record<UploadMode, UploadProviderOption[]> = {
  statements: [
    { id: 'capitec', name: 'Capitec Bank', mode: 'statements' },
    { id: 'discovery', name: 'Discovery Bank', mode: 'statements' },
  ],
  transactions: [
    { id: 'discovery', name: 'Discovery Bank', mode: 'transactions' },
  ],
  payslips: [
    { id: 'Sage', name: 'Sage', mode: 'payslips' },
  ],
};

export function defaultProviderId(mode: UploadMode): string {
  return uploadProviders[mode][0].id;
}


export const uploadTypeDetails: Record<UploadMode, { format: string; providerLabel: string; chooserTitle: string; mimeTypes: string[] }> = {
  statements: { format: 'PDF bank statements', providerLabel: 'Bank', chooserTitle: 'Choose a bank', mimeTypes: ['application/pdf'] },
  transactions: { format: 'CSV transaction exports', providerLabel: 'Transaction provider', chooserTitle: 'Transaction provider',
    mimeTypes: ['text/csv', 'text/comma-separated-values', 'application/vnd.ms-excel'] },
  payslips: { format: 'PDF payslips', providerLabel: 'Payslip provider', chooserTitle: 'Payslip provider', mimeTypes: ['application/pdf'] },
};

export function supportsUploadProvider(mode: UploadMode, providerId: string): boolean {
  return uploadProviders[mode].some((provider) => provider.id === providerId);
}
