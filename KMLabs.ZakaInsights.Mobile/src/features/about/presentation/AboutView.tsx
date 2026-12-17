import * as Application from 'expo-application';
import { useState } from 'react';
import { Image, Platform, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { ControlIcon, type ControlIconName } from '../../../shared/components/ControlIcon';
import { FinancialDataRow } from '../../../shared/components/FinancialDataRow';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { PrivacyPolicyLink } from '../../../shared/privacy/PrivacyPolicyLink';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../theme/layoutTokens';
import { guideGroups, searchFeatureGuides, type FeatureGuideId } from '../viewmodels/featureGuides';
import { installedAppDetails } from '../viewmodels/installedAppDetails';
import appConfig from '../../../../app.json';
import { FeatureGuideSection } from './FeatureGuidesView';

const steps: readonly { icon: ControlIconName; title: string; detail: string }[] = [
  { icon: 'upload', title: 'Import your records', detail: 'Start in Uploads. Choose the type of file and provider, then check the result for each file.' },
  { icon: 'search', title: 'Check what came in', detail: 'Open Transactions or Accounts to confirm the period, records and reported balances.' },
  { icon: 'budgets', title: 'Make a plan', detail: 'Set up a budget or a savings goal. Use Insights, Reports or Chat to understand how it’s going.' },
];

export interface AboutViewProps {
  onBack?: () => void;
  onOpenWorkspace: (id: FeatureGuideId) => void;
  initialTopic?: FeatureGuideId;
}

export function AboutView({ onBack, onOpenWorkspace, initialTopic }: AboutViewProps) {
  const { colors } = useAppTheme();
  const details = installedAppDetails(Application, { name: appConfig.expo.name,
    id: Platform.OS === 'android' ? appConfig.expo.android.package : undefined });
  const [query, setQuery] = useState('');
  const [expanded, setExpanded] = useState<FeatureGuideId | undefined>(initialTopic);
  const matching = searchFeatureGuides(query);
  const searchActive = query.trim().length > 0;

  function renderGuide(id: FeatureGuideId) {
    return <FeatureGuideSection key={id} id={id} expanded={expanded === id}
      onToggle={() => setExpanded((current) => current === id ? undefined : id)} onOpen={() => onOpenWorkspace(id)} />;
  }

  return (
    <Screen backdrop="home" header={<ScreenHeader title="About ZakaInsights" description="Find out what each part of the app does and how to use it." onBack={onBack} />}>
      <View style={styles.page}>
        <Panel style={styles.hero}>
          <View style={styles.brand}>
            <Image source={require('../../../../assets/icon.png')} style={styles.brandIcon} accessibilityIgnoresInvertColors
              accessibilityElementsHidden importantForAccessibility="no-hide-descendants" />
            <View style={styles.brandCopy}>
              <Text style={[typography.compactLabel, { color: colors.informationText }]}>PERSONAL FINANCE</Text>
              <Text accessibilityRole="header" style={[typography.sectionTitle, { color: colors.text }]}>Know where your money goes</Text>
            </View>
          </View>
          <Text style={[typography.bodyLarge, { color: colors.muted }]}>
            Bring your financial records into one place, understand what changed, and plan what to do next.
          </Text>
          <View style={[styles.boundary, { borderTopColor: colors.softBorder }]}>
            <ControlIcon name="info" color={colors.informationText} size={18} />
            <Text style={[typography.caption, styles.flex, { color: colors.muted }]}>
              Based on the files you import. ZakaInsights doesn’t show live bank balances or move money.
            </Text>
          </View>
        </Panel>
        <SearchField label="Find something in About" placeholder="Try “credit utilisation” or “document password”"
          value={query} onChangeText={setQuery} returnKeyType="search" />
        {searchActive ? <>
          <Text accessibilityLiveRegion="polite" style={[typography.caption, { color: colors.muted }]}>
            {matching.length} {matching.length === 1 ? 'topic' : 'topics'} found
          </Text>
          {!matching.length ? <FeedbackNotice title="No matching topics" message="Try a feature name or a shorter phrase."
            tone="info" actionLabel="Clear search" onAction={() => setQuery('')} /> : null}
        </> : initialTopic ? <View style={styles.section}>{renderGuide(initialTopic)}</View> : <>
          <View style={styles.section}>
            <Text accessibilityRole="header" style={[typography.sectionTitle, { color: colors.text }]}>Getting started</Text>
            <Panel style={styles.starter}>
              {steps.map(({ icon, title, detail }, index) => <View key={title} style={[styles.step, index > 0 && {
                borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder,
              }]}>
                <View style={[styles.stepIcon, { backgroundColor: colors.surfaceRaised }]}>
                  <ControlIcon name={icon} color={colors.informationText} size={17} />
                </View>
                <View style={styles.flex}>
                  <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{index + 1}. {title}</Text>
                  <Text style={[typography.body, { color: colors.muted }]}>{detail}</Text>
                </View>
              </View>)}
              <ActionButton label="Open Uploads" icon="upload" variant="secondary" onPress={() => onOpenWorkspace('uploads')} />
            </Panel>
          </View>
        </>}
        {guideGroups.map(({ title, ids }) => {
          const matches = ids.filter((id: FeatureGuideId) => matching.includes(id) && (searchActive || id !== initialTopic));
          if (!matches.length) return null;
          return <View key={title} style={styles.section}>
            <Text accessibilityRole="header" style={[typography.sectionTitle, { color: colors.text }]}>{title}</Text>
            {matches.map(renderGuide)}
          </View>;
        })}
        {!searchActive ? <View style={styles.section}>
          <Text accessibilityRole="header" style={[typography.sectionTitle, { color: colors.text }]}>App details</Text>
          <Panel style={styles.appDetails}>
            <FinancialDataRow label="Installed version" value={details.version ?? 'Unavailable'} separator={false} />
            <FinancialDataRow label="Installed build" value={details.build ?? 'Unavailable'} />
          </Panel>
          <PrivacyPolicyLink />
        </View> : null}
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  page: { gap: spacing.xl },
  section: { gap: spacing.sm },
  hero: { gap: spacing.md, padding: spacing.lg },
  brand: { flexDirection: 'row', alignItems: 'center', gap: spacing.md },
  brandIcon: { width: 52, height: 52, borderRadius: radius.md, flexShrink: 0 },
  brandCopy: { flex: 1, minWidth: 0, gap: spacing.xs },
  boundary: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm, borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.sm },
  flex: { flex: 1, minWidth: 0, gap: spacing.xs },
  starter: { gap: spacing.xs, padding: spacing.md },
  step: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.md, paddingVertical: spacing.sm },
  stepIcon: { width: 34, height: 34, borderRadius: radius.sm, alignItems: 'center', justifyContent: 'center', flexShrink: 0 },
  appDetails: { paddingHorizontal: spacing.md, paddingVertical: spacing.xs },
});
