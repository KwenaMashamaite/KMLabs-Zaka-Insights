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
  carFinance: [{ id: 'volkswagen-financial-services', name: 'Volkswagen Financial Services', mode: 'carFinance' }],
  benefits: [{ id: 'StandardBank', name: 'Standard Bank', mode: 'benefits' }],
  payslips: [
    { id: 'Sage', name: 'Sage', mode: 'payslips' },
  ],
};

export function defaultProviderId(mode: UploadMode): string {
  return uploadProviders[mode][0].id;
}


export const uploadTypeDetails: Record<UploadMode, { format: string; title: string; fileFormat: 'PDF' | 'CSV'; providerLabel: string; chooserTitle: string; mimeTypes: string[] }> = {
  statements: { title: 'Bank statements', fileFormat: 'PDF', format: 'PDF bank statements', providerLabel: 'Bank', chooserTitle: 'Choose a bank', mimeTypes: ['application/pdf'] },
  transactions: { title: 'Transaction exports', fileFormat: 'CSV', format: 'CSV transaction exports', providerLabel: 'Transaction provider', chooserTitle: 'Transaction provider',
    mimeTypes: ['text/csv', 'text/comma-separated-values', 'application/vnd.ms-excel'] },
  carFinance: { title: 'Car finance statements', fileFormat: 'PDF', format: 'PDF car finance statements', providerLabel: 'Finance provider', chooserTitle: 'Choose a finance provider', mimeTypes: ['application/pdf'] },
  benefits: { title: 'Petrol card statements', fileFormat: 'PDF', format: 'PDF petrol-card benefit statements', providerLabel: 'Petrol card provider', chooserTitle: 'Petrol card provider', mimeTypes: ['application/pdf'] },
  payslips: { title: 'Payslips', fileFormat: 'PDF', format: 'PDF payslips', providerLabel: 'Payslip provider', chooserTitle: 'Payslip provider', mimeTypes: ['application/pdf'] },
};

export function supportsUploadProvider(mode: UploadMode, providerId: string): boolean {
  return uploadProviders[mode].some((provider) => provider.id === providerId);
}

/** Resolve only supported mode and provider pairs to their actual import route. */
export function uploadImportPath(mode: UploadMode, providerId: string): string | undefined {
  if (!supportsUploadProvider(mode, providerId)) return undefined;
  const provider = encodeURIComponent(providerId);
  switch (mode) {
    case 'statements': return '/api/' + provider + '-bank/statements/import/pdf';
    case 'transactions': return '/api/' + provider + '-bank/transactions/import/csv';
    case 'payslips': return '/api/salary/payslips/import/' + provider;
    case 'carFinance': return '/api/loans/car-finance/import/' + provider;
    case 'benefits': return '/api/benefits/PetrolCard/import/' + provider;
  }
}
