import { UploadMode, UploadProviderOption } from './UploadApiTypes';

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
