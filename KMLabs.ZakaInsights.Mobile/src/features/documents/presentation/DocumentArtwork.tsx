import { StyleSheet, Text, View } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, typography } from '../../../theme/layoutTokens';
import type { LibraryDocument } from '../models/LibraryDocument';
import { documentRow, libraryDocumentGroup } from '../viewmodels/filterDocumentLibrary';

export function DocumentArtwork({ document, size = 44 }: { document: LibraryDocument; size?: number }) {
  const { colors } = useAppTheme();
  const group = libraryDocumentGroup(document);
  if (group === 'carFinance') return <AppArtwork name="carFinance" size={size} />;
  if (group === 'statements') return <BankProviderIcon provider={documentRow(document).provider} size={size} />;
  const tint = colors.feedback[group === 'payslips' ? 'success' : 'info'];
  return <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" style={[styles.frame, { width: size, height: size }]}>
    <AppArtwork name={group === 'budgets' ? 'reports' : 'receipt'} size={size} />
    <Text style={[typography.caption, styles.badge, { color: tint.foreground, backgroundColor: tint.surface, borderColor: tint.border }]}>PDF</Text>
  </View>;
}
const styles = StyleSheet.create({
  frame: { alignItems: 'center', justifyContent: 'center', flexShrink: 0 },
  badge: { position: 'absolute', bottom: 0, fontWeight: '700', borderRadius: radius.sm, borderWidth: StyleSheet.hairlineWidth, paddingHorizontal: 4 },
});
