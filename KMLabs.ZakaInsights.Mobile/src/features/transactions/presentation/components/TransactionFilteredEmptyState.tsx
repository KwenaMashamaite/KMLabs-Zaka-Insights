import { StyleSheet, Text } from 'react-native';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { Panel } from '../../../../shared/components/Panel';
import { TextLink } from '../../../../shared/components/TextLink';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { spacing, typography } from '../../../../theme/layoutTokens';

export function TransactionFilteredEmptyState({ onEditFilters }: { onEditFilters: () => void }) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return <Panel style={styles.card}>
    <AppArtwork name="filter" size={38} />
    <Text accessibilityRole="header" style={[typography.contentHeading, styles.center, { color: colors.text }]}>No matching transactions</Text>
    <Text style={[typography.body, styles.center, { color: colors.muted }]}>Try a different period or remove a filter.</Text>
    <TextLink label="Edit filters" onPress={() => { interact(); onEditFilters(); }} />
  </Panel>;
}

const styles = StyleSheet.create({
  card: { alignItems: 'center', gap: spacing.md, paddingVertical: spacing.xl },
  center: { textAlign: 'center' },
});
