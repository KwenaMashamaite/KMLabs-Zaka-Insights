export type FinancialChatFollowUpMode = 'queue' | 'immediate';

export function financialChatFollowUpMode(value: unknown): FinancialChatFollowUpMode {
  return value === 'immediate' ? 'immediate' : 'queue';
}

export function financialChatTurnId(): string {
  if (typeof globalThis.crypto?.randomUUID === 'function') return globalThis.crypto.randomUUID();
  // An owner-scoped correlation identifier, never a credential.
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (part) => {
    const nibble = Math.floor(Math.random() * 16);
    return (part === 'x' ? nibble : (nibble & 3) | 8).toString(16);
  });
}
