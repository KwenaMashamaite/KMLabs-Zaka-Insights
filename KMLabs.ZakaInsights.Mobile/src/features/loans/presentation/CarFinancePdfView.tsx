import { useCallback } from 'react';
import { ProtectedPdfView } from '../../documents/presentation/ProtectedPdfView';
import type { DocumentLibraryClient } from '../../documents/services/DocumentLibraryClient';
import type { DocumentPdfClient } from '../../documents/services/DocumentPdfClient';
import { libraryDocumentGroup } from '../../documents/viewmodels/filterDocumentLibrary';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';

/** Reuses the document password, secure preview and download workflow for retained finance statements. */
export function CarFinancePdfView({ client, pdf, documentId, passwordClient, onBack }: {
  client: DocumentLibraryClient; pdf: DocumentPdfClient; documentId: number; passwordClient: IUploadsApiClient; onBack: () => void;
}) {
  const read = useCallback(async (signal: AbortSignal) => {
    const matches = (await client.list(signal)).filter((d) => d.id === String(documentId) && d.isStored && libraryDocumentGroup(d) === 'carFinance');
    if (matches.length !== 1) return null;
    return { bytes: await pdf.read(matches[0], signal), fileName: matches[0].fileName };
  }, [client, pdf, documentId]);

  return <ProtectedPdfView downloadOnly title="Car finance statement" scope={'car-finance:' + documentId}
    passwordClient={passwordClient} read={read} onBack={onBack} />;
}
