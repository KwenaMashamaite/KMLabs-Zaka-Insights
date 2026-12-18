import { Pressable, StyleSheet, Text, View } from 'react-native';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { BankProviderIcon } from '../../../shared/components/BankProviderIcon';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';
import type { PetrolStatementIdentity } from '../models/PetrolStatementIdentity';
import { benefitStatementMonth } from '../viewmodels/petrolCardStatements';
import { petrolStatementDocumentId } from '../viewmodels/petrolStatementDetail';

export function PetrolStatementHistory({ card, onPdf }: { card: PetrolCardBenefit; onPdf: (identity: PetrolStatementIdentity) => void }) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const bank = bankProviderPresentation(card.provider).label;
  const entries = [...card.statements].sort((a, b) => b.statementMonth.localeCompare(a.statementMonth) || b.id - a.id);

  return <View style={styles.stack}>
    <View style={styles.heading}>
      <Text accessibilityRole="header" style={[typography.sectionTitle, styles.copy, { color: colors.text }]}>Statement history</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{entries.length} {entries.length === 1 ? 'statement' : 'statements'}</Text>
    </View>
    {!entries.length ? <FeedbackNotice title="No statements yet" tone="info" /> : entries.map((item) => {
      const title = benefitStatementMonth(item.statementMonth) || 'Statement';
      const hasPdf = petrolStatementDocumentId(item) !== undefined;
      const content = <>
        <View style={styles.artwork}>
          <AppArtwork name="documents" size={45} />
          {hasPdf ? <Text accessible={false} importantForAccessibility="no" style={[typography.compactLabel, styles.pdf,
            { backgroundColor: colors.feedback.error.surface, color: colors.feedback.error.foreground, borderColor: colors.feedback.error.border }]}>PDF</Text> : null}
        </View>
        <View style={styles.copy}>
          <Text style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
          <View style={styles.provider}>
            <BankProviderIcon provider={card.provider} />
            <Text style={[typography.body, styles.copy, { color: colors.muted }]}>{bank}</Text>
          </View>
          {!hasPdf ? <Text style={[typography.caption, { color: colors.muted }]}>PDF unavailable</Text> : null}
        </View>
        {hasPdf ? <ControlIcon name="chevron-right" color={colors.muted} size={19} /> : null}
      </>;
      return <Panel key={item.id} style={styles.panel}>
        {hasPdf ? <Pressable accessibilityRole="button" accessibilityLabel={title + ', ' + bank}
          accessibilityHint="Opens the statement PDF"
          onPress={() => { recordInteraction(); onPdf({ provider: card.provider, cardId: card.id, statementId: item.id }); }}
          style={({ pressed }) => [styles.entry, pressed && styles.pressed]}>{content}</Pressable> : <View style={styles.entry}>{content}</View>}
      </Panel>;
    })}
  </View>;
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  heading: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', columnGap: spacing.md, rowGap: spacing.xs },
  panel: { padding: 0 },
  entry: { minHeight: 76, flexDirection: 'row', alignItems: 'center', gap: spacing.md, paddingHorizontal: spacing.md, paddingVertical: spacing.sm },
  artwork: { flexShrink: 0, alignItems: 'center', justifyContent: 'center', minHeight: 48, width: 49 },
  pdf: { position: 'absolute', bottom: 0, borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.sm, paddingHorizontal: spacing.xs },
  provider: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  pressed: { opacity: 0.74 },
});
