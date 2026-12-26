import { useEffect, useRef, useState } from 'react';
import { usePreventRemove } from '@react-navigation/native';
import { Icon } from 'kmlabs.components.reactnative';
import { ActivityIndicator, Platform, Pressable, StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { Panel } from '../../../shared/components/Panel';
import { ControlIcon, type ControlIconName } from '../../../shared/components/ControlIcon';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import type { LibraryDocument } from '../models/LibraryDocument';
import type { DocumentLibraryClient } from '../services/DocumentLibraryClient';
import type { DocumentPdfClient } from '../services/DocumentPdfClient';
import type { BudgetReportEmailClient } from '../services/BudgetReportEmailClient';
import { readProtectedDocument } from '../services/documentAccess';
import { downloadNativePdf, openNativePdf } from '../services/nativePdfActions';
import { documentPdfPath } from '../viewmodels/documentPdf';
import { libraryDocumentGroup } from '../viewmodels/filterDocumentLibrary';
import { DocumentRow } from './DocumentRow';
import { BudgetReportEmailConfirmation, BudgetReportEmailFeedback, useBudgetReportEmail } from './BudgetReportEmailAction';

type PdfAction = 'preview' | 'download';

export function DocumentActionSheet({ document, client, pdf, passwordClient, emailClient, onClose, onPasswordRequired }: {
  document: LibraryDocument; client: DocumentLibraryClient; pdf: DocumentPdfClient; passwordClient: IUploadsApiClient;
  emailClient: BudgetReportEmailClient; onClose: () => void; onPasswordRequired: () => void;
}) {
  const { colors } = useAppTheme();
  const [busy, setBusy] = useState<PdfAction>();
  const [error, setError] = useState<string>();
  const [saved, setSaved] = useState(false);
  const flight = useRef<AbortController | undefined>(undefined);
  const email = useBudgetReportEmail(emailClient, document);
  usePreventRemove(!!busy, () => {});
  useEffect(() => () => flight.current?.abort(), []);
  const group = libraryDocumentGroup(document);
  const title = group === 'budgets' ? 'Budget report' : group === 'payslips' ? 'Payslip' : group === 'carFinance' ? 'Car finance statement' : 'Bank statement';

  async function open(action: PdfAction) {
    if (flight.current || email.busy || !documentPdfPath(document)) return;
    const controller = new AbortController();
    flight.current = controller;
    setBusy(action);
    setError(undefined);
    setSaved(false);
    try {
      const result = await readProtectedDocument(passwordClient, controller.signal, async () => {
        const matches = (await client.list(controller.signal)).filter((item) =>
          item.id === document.id && item.isStored === document.isStored && String(item.kind) === String(document.kind));
        if (matches.length !== 1 || !documentPdfPath(matches[0])) return null;
        return { bytes: await pdf.read(matches[0], controller.signal), fileName: matches[0].fileName };
      });
      if (controller.signal.aborted) return;
      if (result.kind === 'password') { onPasswordRequired(); return; }
      if (!result.data) { setError('This PDF is no longer available. Refresh the document list.'); return; }
      const { bytes, fileName } = result.data;
      if (action === 'download') {
        const outcome = await downloadNativePdf(bytes, fileName, false);
        if (controller.signal.aborted) return;
        if (outcome === 'saved') setSaved(true);
        else if (outcome === 'failed' || outcome === 'unavailable') setError('Couldn’t save this PDF. Try choosing a different folder.');
      } else {
        const outcome = await openNativePdf(bytes, 'preview', fileName);
        if (!controller.signal.aborted && outcome !== 'opened') setError('Couldn’t open a PDF viewer. Try downloading the PDF instead.');
      }
    } catch {
      if (!controller.signal.aborted) setError('Couldn’t load this PDF. Please try again.');
    } finally {
      flight.current = undefined;
      if (!controller.signal.aborted) setBusy(undefined);
    }
  }

  if (email.confirm) return <BudgetReportEmailConfirmation key="email" model={email} document={document} />;

  const disabled = !!busy || email.busy;
  return <BottomSheet key="actions" visible title={title} dismissible={!disabled} onClose={onClose}
    successToast={saved ? { title: 'PDF saved', detail: 'The original PDF is in the folder you selected.' } : null}
    onSuccessToastShown={() => setSaved(false)}>
    <View style={styles.stack}>
      <DocumentRow document={document} details />
      <FeedbackNotice title="Document password" message="If your PDF viewer asks for a password, use your document password." tone="info" variant="panel" />
      <Panel>
        {Platform.OS === 'android' ? <DocumentActionRow icon="preview" label="Preview PDF" disabled={disabled} busy={busy === 'preview'}
          onPress={() => { void open('preview'); }} divider /> : null}
        <DocumentActionRow icon="download" label="Download PDF" disabled={disabled} busy={busy === 'download'}
          onPress={() => { void open('download'); }} divider={email.capability.data === true && !email.capability.failure} />
        {email.capability.data === true && !email.capability.failure ? <DocumentActionRow icon="mail" label="Email this report"
          disabled={disabled || email.queued || email.capability.activity !== 'idle'} onPress={email.start} /> : null}
      </Panel>
      <BudgetReportEmailFeedback model={email} />
      {error ? <FeedbackNotice title="PDF action unavailable" message={error} /> : null}
    </View>
  </BottomSheet>;
}

function DocumentActionRow({ icon, label, onPress, disabled, busy, divider }: {
  icon: ControlIconName | 'preview'; label: string; onPress: () => void; disabled: boolean; busy?: boolean; divider?: boolean;
}) {
  const { colors } = useAppTheme();
  return <Pressable accessibilityRole="button" accessibilityState={{ disabled, busy: !!busy }} disabled={disabled} onPress={onPress}
    style={[styles.action, divider && { borderBottomWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }, { opacity: disabled && !busy ? 0.6 : 1 }]}>
    {busy ? <ActivityIndicator color={colors.informationText} /> : icon === 'preview' ? <Icon name="eye" color={colors.informationText} size={24} /> : <ControlIcon name={icon} color={colors.informationText} size={24} />}
    <Text style={[typography.contentHeading, styles.label, { color: colors.text }]}>{label}</Text>
    <ControlIcon name="chevron-right" color={colors.muted} size={18} />
  </Pressable>;
}
const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  action: { flexDirection: 'row', alignItems: 'center', minHeight: 50, gap: spacing.md, paddingVertical: spacing.sm },
  label: { flex: 1, minWidth: 0 },
});
