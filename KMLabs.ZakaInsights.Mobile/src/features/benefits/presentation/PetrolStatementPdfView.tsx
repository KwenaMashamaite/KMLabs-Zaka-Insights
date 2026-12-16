import { useCallback } from 'react';
import { ProtectedPdfView } from '../../documents/presentation/ProtectedPdfView';
import type { DocumentPdfClient } from '../../documents/services/DocumentPdfClient';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import type { PetrolStatementIdentity } from '../models/PetrolStatementIdentity';
import type { BenefitsApiClient } from '../services/BenefitsApiClient';
import { exactPetrolStatement } from '../viewmodels/petrolStatementDetail';
import { benefitProviderName } from '../viewmodels/petrolCardStatements';

export function PetrolStatementPdfView({ identity, client, pdf, passwordClient, onBack }: {
  identity: PetrolStatementIdentity; client: BenefitsApiClient; pdf: DocumentPdfClient; passwordClient: IUploadsApiClient; onBack: () => void;
}) {
  const read = useCallback(async (signal: AbortSignal) => {
    const selected = exactPetrolStatement(await client.getPetrolCards(signal), identity);
    const id = selected?.statement.documentId;
    if (typeof id !== 'number' || !Number.isSafeInteger(id) || id < 1) return null;
    return pdf.read({ id: String(id), isStored: true }, signal);
  }, [client, identity, pdf]);
  return <ProtectedPdfView scope={JSON.stringify(identity)} title="Statement PDF" subtitle={benefitProviderName(identity.provider)}
    passwordClient={passwordClient} read={read} onBack={onBack} />;
}
