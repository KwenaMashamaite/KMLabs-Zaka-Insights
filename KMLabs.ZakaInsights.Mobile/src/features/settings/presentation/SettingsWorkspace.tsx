import { useCallback, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { SettingsEditorId } from '../viewmodels/settingsEditors';
import type { SettingsSectionId } from '../models/SettingsSectionId';
import type { SettingsReadClient } from '../services/SettingsReadClient';
import { settingsDirectory } from '../viewmodels/settingsDirectory';

const unavailableFeatures = new Set<string>();

export function SettingsWorkspace({ client, onBack, onOpen }: { client: SettingsReadClient; onBack: () => void;
  onOpen: (id: SettingsSectionId, features: string[]) => void }) {
  const [query, setQuery] = useState('');
  const load = useCallback((signal: AbortSignal) => client.getAvailability(signal), [client]);
  const state = useLoadBoundary('settings-availability', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const features = state.data ?? unavailableFeatures;
  const sections = settingsDirectory(query, features);

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Settings" subtitle="Preferences, security and integrations" onBack={onBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        <SearchField placeholder="Search settings" value={query} onChangeText={setQuery} />
        {state.failure ? <FeedbackNotice title={state.data ? 'Couldn’t refresh settings' : 'Some settings are unavailable'}
          message={loadFailureCopy(state.failure, !!state.data)} actionLabel="Try again" onAction={refresh} /> : null}
        {state.activity === 'initial' ? <FeedbackNotice title="Checking optional settings…" tone="info" compact /> : null}
        {sections.map((section) => <Panel key={section.id} style={styles.stack}>
          <SheetAction icon={section.id === 'security' ? 'lock' : section.id === 'notifications' ? 'mail' : section.id === 'financial' ? 'wallet' : section.id === 'reports' ? 'receipt' : 'info'} label={section.title} hint={query.trim() ? section.options.map(({ label }) => label).join(' · ') : section.summary}
            onPress={() => onOpen(section.id, [...features])} />
        </Panel>)}
        {!sections.length ? <FeedbackNotice title="No matching settings" message="Try searching for a section or a setting name."
          tone="info" variant="panel" actionLabel="Clear search" onAction={() => setQuery('')} /> : null}
      </View>
    </Screen>
  );
}

export function SettingsSection({ client, id, featureNames, onBack, onEdit }: {
  client: SettingsReadClient; id: SettingsSectionId; featureNames: string[]; onBack: () => void; onEdit: (id: SettingsEditorId) => void;
}) {
  const { colors, themeMode } = useAppTheme();
  const section = settingsDirectory('', new Set(featureNames)).find((item) => item.id === id);
  const load = useCallback((signal: AbortSignal) => client.getSection(id, signal), [client, id]);
  const state = useLoadBoundary('settings-section:' + id, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);

  return (
    <Screen header={<ScreenHeader eyebrow="Settings" title={section?.title ?? 'Settings'} subtitle={section?.summary} onBack={onBack} />}
      refreshControl={refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading settings" failureTitle="Settings unavailable" empty={!section?.options.length}
        emptyTitle="No options available" emptyMessage="This section does not have any available options." onRetry={refresh}>
        <View style={styles.stack}>
          {section?.options.map(({ label, field }) => {
            const value = field ? state.data?.[field] : undefined;
            const schedule = id === 'reports' && label === 'Scheduled budget report delivery' && typeof state.data?.dayOfMonth === 'number' && typeof state.data.runAt === 'string'
              ? 'Day ' + state.data.dayOfMonth + ' at ' + state.data.runAt.slice(0, 5) + (typeof state.data.timeZoneId === 'string' ? ' · ' + state.data.timeZoneId : '') : undefined;
            const detail = id === 'appearance' ? 'Follows your device · ' + (themeMode === 'dark' ? 'Dark' : 'Light')
              : field === 'isSet' && typeof value === 'boolean' ? value ? 'Password set' : 'No password set'
              : typeof value === 'boolean' ? value ? 'On' : 'Off' : schedule;
            return <Panel key={label} style={styles.stack}>
              <Text style={[typography.contentHeading, { color: colors.text }]}>{label}</Text>
              {detail ? <Text style={[typography.body, { color: colors.muted }]}>{detail}</Text> : null}
            </Panel>;
          })}
          {id === 'notifications' ? <SheetAction icon="mail" label="Email preferences" onPress={() => onEdit('email')} /> : null}
          {id === 'financial' ? <SheetAction icon="edit" label="Transaction preferences" onPress={() => onEdit('transactions')} /> : null}
          {(id !== 'appearance' && id !== 'notifications' && id !== 'financial') ? <Text style={[typography.caption, { color: colors.muted }]}>This screen shows settings without changing them.</Text> : null}
          <ActionButton label="Back to Settings" variant="secondary" onPress={onBack} />
        </View>
      </LoadBoundary>
    </Screen>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
