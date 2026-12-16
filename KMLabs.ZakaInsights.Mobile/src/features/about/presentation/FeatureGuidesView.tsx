import { useState } from 'react';
import { Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import { featureGuides, primaryGuides, secondaryGuides } from '../viewmodels/featureGuides';
import type { FeatureGuideId } from '../viewmodels/featureGuides';

export function FeatureGuidesView({ onBack, onOpenGuide }: { onBack: () => void; onOpenGuide: (key: FeatureGuideId) => void }) {
  const [more, setMore] = useState(false);
  return <Screen backdrop="home" header={<ScreenHeader eyebrow="About" title={more ? 'More feature guides' : 'Feature guides'}
    subtitle="Get to know your workspace" onBack={more ? () => setMore(false) : onBack} />}>
    <View style={{ gap: spacing.sm }}>
      {(more ? secondaryGuides : primaryGuides).map((key) => <SheetAction key={key} icon="info" label={featureGuides[key].title}
        hint={featureGuides[key].intro} onPress={() => onOpenGuide(key)} />)}
      {!more ? <SheetAction icon="chevron-right" label="More feature guides" hint="Reports, accounts, documents and more"
        onPress={() => setMore(true)} /> : null}
    </View>
  </Screen>;
}

export function FeatureGuideView({ id, onBack, onOpen }: { id: FeatureGuideId; onBack: () => void; onOpen: () => void }) {
  const { colors } = useAppTheme();
  const guide = featureGuides[id];
  return <Screen backdrop="home" header={<ScreenHeader eyebrow="Feature guides" title={guide.title} subtitle={guide.intro} onBack={onBack} />}
    footer={<ActionButton label={'Open ' + guide.title} onPress={onOpen} />}>
    <View style={{ gap: spacing.md }}>
      {guide.sections.map(([heading, copy]) => <Panel key={heading} style={{ gap: spacing.xs }}>
        <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{heading}</Text>
        <Text style={[typography.body, { color: colors.muted }]}>{copy}</Text>
      </Panel>)}
    </View>
  </Screen>;
}
