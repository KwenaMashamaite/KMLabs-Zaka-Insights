import { useCallback } from 'react';
import { ProtectedPdfView } from '../../documents/presentation/ProtectedPdfView';
import type { DocumentPdfClient } from '../../documents/services/DocumentPdfClient';
import type { ITransactionsApiClient } from '../../transactions/services/ITransactionsApiClient';
import { formatMonth } from '../../transactions/viewmodels/transactionFormatting';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import type { AccountIdentity } from '../models/AccountIdentity';
import { accountStatementHistory } from '../viewmodels/accountStatementHistory';
import { maskedPortfolioNumber, portfolioProviderLabel, sameAccount } from '../viewmodels/accountPortfolio';

export function AccountStatementPdfView({ identity, month, documentId, accounts, pdf, passwordClient, onBack }: {
  identity: AccountIdentity; month: string; documentId: number; accounts: Pick<ITransactionsApiClient, 'getAccounts'>;
  pdf: DocumentPdfClient; passwordClient: IUploadsApiClient; onBack: () => void;
}) {
  const read = useCallback(async (signal: AbortSignal) => {
    const account = (await accounts.getAccounts(signal)).find((item) => sameAccount(item, identity));
    const selected = account && accountStatementHistory(account).find((item) => item.month === month);
    return selected?.documentId === documentId ? pdf.read({ id: String(documentId), isStored: true }, signal) : null;
  }, [accounts, identity, month, documentId, pdf]);
  return <ProtectedPdfView scope={JSON.stringify([identity, month, documentId])} title={formatMonth(month)}
    subtitle={portfolioProviderLabel(identity.provider) + ' · ' + maskedPortfolioNumber(identity.accountNumber)}
    fileName={'Statement_' + formatMonth(month).replace(/ /g, '_') + '.pdf'}
    read={read} passwordClient={passwordClient} onBack={onBack} />;
}
