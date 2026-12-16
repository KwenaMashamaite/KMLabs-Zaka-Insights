import { Image, Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { featureGuides, type FeatureGuideId, type GuideDetailArtwork } from '../viewmodels/featureGuides';
import { detailArtwork, guideArtwork } from './guideArtwork';

const numbered: readonly FeatureGuideId[] = ['budgets'];
const evidence: readonly FeatureGuideId[] = ['home', 'accounts', 'insights', 'loans'];

export function FeatureGuideSection({ id, expanded, onToggle, onOpen }: {
  id: FeatureGuideId; expanded: boolean; onToggle: () => void; onOpen: () => void;
}) {
  const { colors } = useAppTheme();
  const guide = featureGuides[id];
  const body = guide.sections;
  const isUploads = id === 'uploads';

  return <View style={[styles.card, { borderColor: expanded ? colors.border : colors.softBorder, backgroundColor: colors.surface }]}>
    <Pressable accessibilityRole="button" accessibilityLabel={guide.title}
      accessibilityHint={guide.intro} accessibilityState={{ expanded }} onPress={onToggle}
      style={({ pressed }) => [styles.summary, pressed && styles.pressed]}>
      <View style={[styles.art, { backgroundColor: colors.surfaceRaised }]} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
        <Image source={guideArtwork[id]} resizeMode="contain" style={styles.artImage} accessibilityIgnoresInvertColors />
      </View>
      <View style={styles.copy}>
        <Text style={[typography.contentHeading, { color: colors.text }]}>{guide.title}</Text>
        <Text style={[typography.caption, { color: colors.muted }]}>{guide.intro}</Text>
      </View>
      <ControlIcon name={expanded ? 'chevron-down' : 'chevron-right'} color={colors.muted} size={17} />
    </Pressable>
    {expanded ? <View style={[styles.details, { borderColor: colors.softBorder }]}>
      <View style={styles.location}>
        <Text style={[typography.compactLabel, styles.copy, { color: colors.informationText }]}>{guide.location}</Text>
      </View>
      {isUploads ? <>
        <Subsection heading={body[0][0]} copy={body[0][1]} art={body[0][2]} />
        <Panel style={styles.fileList}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Supported files and providers</Text>
          {body.slice(1).map(([heading, copy, art], index) => <Subsection key={heading} heading={heading} copy={copy}
            art={art} separated={index > 0} />)}
        </Panel>
      </> : body.map(([heading, copy, art], index) => {
        const content = <Subsection heading={heading} copy={copy} art={art}
          number={numbered.includes(id) ? index + 1 : undefined} separated={!evidence.includes(id) && index > 0} />;
        if (id === 'chat' && index === 2) {
          return <Panel key={heading} style={{ ...styles.context, backgroundColor: colors.feedback.info.surface, borderColor: colors.feedback.info.border }}>
            {content}
          </Panel>;
        }
        return evidence.includes(id) ? <Panel key={heading} style={styles.context}>{content}</Panel> : <View key={heading}>{content}</View>;
      })}
      <ActionButton label={id === 'benefits' ? 'Open Benefits' : 'Open ' + guide.title.replace(' & sign-in', '')}
        accessibilityLabel={`Open ${guide.location.replace(/^Bottom tab → |^More → (Preferences & app → )?/, '')}`}
        variant="secondary" trailingIcon="chevron-right" onPress={onOpen} />
    </View> : null}
  </View>;
}

function Subsection({ heading, copy, art, number, separated = false }: {
  heading: string; copy: string; art: GuideDetailArtwork; number?: number; separated?: boolean;
}) {
  const { colors } = useAppTheme();
  return <View style={[styles.subsection, separated && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
    <View style={[styles.subIcon, { backgroundColor: colors.surfaceRaised }]} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
      {number ? <Text accessibilityElementsHidden importantForAccessibility="no-hide-descendants"
        style={[typography.compactLabel, { color: colors.text }]}>{number}</Text> : <Image source={detailArtwork[art]} style={styles.subArtwork} resizeMode="contain" accessibilityIgnoresInvertColors />}
    </View>
    <View style={styles.copy}>
      <Text accessibilityRole="header" style={[typography.bodyLarge, styles.subTitle, { color: colors.text }]}>{heading}</Text>
      <Text style={[typography.body, { color: colors.muted }]}>{copy}</Text>
    </View>
  </View>;
}

const styles = StyleSheet.create({
  card: { borderRadius: radius.lg, borderWidth: 1, overflow: 'hidden' },
  summary: { alignItems: 'center', flexDirection: 'row', gap: spacing.md, padding: spacing.md, minHeight: 68 },
  pressed: { opacity: 0.7 },
  art: { width: 52, height: 52, alignItems: 'center', justifyContent: 'center', borderRadius: radius.md, flexShrink: 0 },
  artImage: { width: 49, height: 49 },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  details: { borderTopWidth: StyleSheet.hairlineWidth, gap: spacing.sm, padding: spacing.md },
  location: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm, paddingBottom: spacing.sm },
  fileList: { padding: spacing.md, gap: spacing.xs },
  context: { paddingHorizontal: spacing.md, paddingVertical: spacing.xs },
  subsection: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm, paddingVertical: spacing.sm },
  subIcon: { width: 28, height: 28, alignItems: 'center', justifyContent: 'center', borderRadius: radius.sm, flexShrink: 0 },
  subArtwork: { width: 26, height: 26 },
  subTitle: { fontWeight: '800' },
});
