import { BudgetReportEmailAction } from './BudgetReportEmailAction';
import type { BudgetReportEmailClient } from '../services/BudgetReportEmailClient';
import { selectedBudgetEmailPath } from '../viewmodels/budgetReportEmail';
import { useCallback } from 'react';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import type { LibraryDocument } from '../models/LibraryDocument';
import type { DocumentLibraryClient } from '../services/DocumentLibraryClient';
import type { DocumentPdfClient } from '../services/DocumentPdfClient';
import { documentPdfPath } from '../viewmodels/documentPdf';
import { ProtectedPdfView } from './ProtectedPdfView';

export function LibraryPdfView({ document, client, pdf, passwordClient, onBack, emailClient }: {
  document: LibraryDocument; client: DocumentLibraryClient; pdf: DocumentPdfClient; emailClient: BudgetReportEmailClient; passwordClient: IUploadsApiClient; onBack: () => void;
}) {
  const read = useCallback(async (signal: AbortSignal) => {
    const matches = (await client.list(signal)).filter((item) =>
      item.id === document.id && item.isStored === document.isStored && String(item.kind) === String(document.kind));
    if (matches.length !== 1 || !documentPdfPath(matches[0])) return null;
    return pdf.read(matches[0], signal);
  }, [client, document.id, document.isStored, document.kind, pdf]);
  return <ProtectedPdfView downloadOnly title={document.name} subtitle={document.description} fileName={document.fileName}
    scope={JSON.stringify([document.id, document.isStored, document.kind])} read={read} passwordClient={passwordClient} onBack={onBack}
    actions={selectedBudgetEmailPath(document) ? <BudgetReportEmailAction client={emailClient} document={document} /> : undefined} />;
}
