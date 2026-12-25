import { Pressable, StyleSheet, Text, View, type StyleProp, type ViewStyle } from 'react-native';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { LibraryDocument } from '../models/LibraryDocument';
import { documentRow, libraryDocumentGroup } from '../viewmodels/filterDocumentLibrary';
import { DocumentArtwork } from './DocumentArtwork';

export function DocumentRow({ document, onPress, style, details = false }: {
  document: LibraryDocument; onPress?: () => void; style?: StyleProp<ViewStyle>; details?: boolean;
}) {
  const { colors } = useAppTheme();
  const data = documentRow(document);
  const group = libraryDocumentGroup(document);
  const content = <>
    <DocumentArtwork document={document} size={details ? 58 : 44} />
    <View style={styles.text}>
      <Text style={[typography.contentHeading, { color: colors.text }]}>{data.title}</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{details && group === 'budgets' ? data.period : data.subtitle}</Text>
      {details && (group === 'statements' || group === 'carFinance') && data.period !== data.subtitle ? <Text style={[typography.body, { color: colors.muted }]}>{data.period}</Text> : null}
      {details ? <Text style={[typography.caption, { color: colors.muted }]}>{document.fileName}</Text> : !onPress ? <Text style={[typography.caption, { color: colors.muted }]}>PDF unavailable</Text> : null}
    </View>
    {onPress ? <ControlIcon name="chevron-right" color={colors.muted} size={18} /> : null}
  </>;
  return onPress ? <Pressable accessibilityRole="button" onPress={onPress} style={[styles.row, style]}>{content}</Pressable>
    : <View style={[styles.row, style]}>{content}</View>;
}
const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', minHeight: 64, gap: spacing.md, paddingVertical: spacing.sm },
  text: { flex: 1, minWidth: 0, gap: spacing.xs },
});
