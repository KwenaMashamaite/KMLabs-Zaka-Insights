import type { SettingsEditorDefinition } from '../models/SettingsEditorDefinition';

export const settingsEditors = {
  transactions: {
    title: 'Transaction preferences', subtitle: 'Display and transfer matching', path: 'financial',
    notice: 'Matching changes how imported transfers are shown. Your personal rules and original transactions are not deleted.',
    fields: [
      { key: 'unprocessedTransactionsEnabled', label: 'Unprocessed transactions', description: 'Show transactions that haven’t been processed yet.', kind: 'boolean' },
      { key: 'internalTransferMatchingEnabled', label: 'Internal transfer matching', description: 'Match eligible transfers within one bank.', kind: 'boolean' },
      { key: 'crossBankTransferMatchingEnabled', label: 'Cross-bank transfer matching', description: 'Match eligible transfers across banks.', kind: 'boolean' },
    ],
  },
} satisfies Record<string, SettingsEditorDefinition>;

export type SettingsEditorId = keyof typeof settingsEditors;
