import { useCallback } from 'react';
import { ProtectedPdfView } from '../../documents/presentation/ProtectedPdfView';
import type { DocumentPdfClient } from '../../documents/services/DocumentPdfClient';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import type { PetrolStatementIdentity } from '../models/PetrolStatementIdentity';
import type { BenefitsApiClient } from '../services/BenefitsApiClient';
import { exactPetrolStatement, petrolStatementDocumentId } from '../viewmodels/petrolStatementDetail';
import { PetrolStatementPreview } from './PetrolStatementPreview';
import type { PetrolStatementPreviewData } from './PetrolStatementPreview';

export function PetrolStatementPdfView({ identity, client, pdf, passwordClient, onBack }: {
  identity: PetrolStatementIdentity; client: BenefitsApiClient; pdf: DocumentPdfClient; passwordClient: IUploadsApiClient; onBack: () => void;
}) {
  const read = useCallback(async (signal: AbortSignal) => {
    const selected = exactPetrolStatement(await client.getPetrolCards(signal), identity);
    const id = petrolStatementDocumentId(selected?.statement);
    if (!selected || id === undefined) return null;
    const bytes = await pdf.read({ id: String(id), isStored: true }, signal);
    return { bytes, fileName: 'Petrol-card-statement-' + selected.statement.statementMonth.slice(0, 7) + '.pdf',
      preview: { provider: selected.card.provider, statement: selected.statement } };
  }, [client, identity, pdf]);
  return <ProtectedPdfView<PetrolStatementPreviewData> scope={JSON.stringify(identity)} title="Statement PDF"
    presentation={{ description: 'View or download your petrol card statement.', renderPreview: (preview) => <PetrolStatementPreview {...preview} /> }}
    passwordClient={passwordClient} read={read} onBack={onBack} />;
}
