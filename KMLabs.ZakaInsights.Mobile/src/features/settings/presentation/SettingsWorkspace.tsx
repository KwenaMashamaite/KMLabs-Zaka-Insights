import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { AgentToolPermissionsView } from './AgentToolPermissionsView';
import { searchIndividualSettings } from '../viewmodels/settingsSearch';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import type { ThemePreference } from '../../../theme/themePreference';
import { useCallback, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SearchField } from '../../../shared/components/SearchField';
import { SheetAction } from '../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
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

export function SettingsWorkspace({ client, onBack, onOpen, onEditor, onTokenSearch }: { client: SettingsReadClient; onBack: () => void;
  onOpen: (id: SettingsSectionId, features: string[]) => void;
  onEditor: (id: SettingsEditorId, features: string[]) => void; onTokenSearch: () => void }) {
  const [query, setQuery] = useState('');
  const load = useCallback((signal: AbortSignal) => client.getAvailability(signal), [client]);
  const state = useLoadBoundary('settings-availability', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const features = state.data ?? unavailableFeatures;
  const sections = settingsDirectory(query, features);
  const matches = searchIndividualSettings(query, features);

  return (
    <Screen backdrop="home" header={<ScreenHeader title="Settings" description="Change your preferences, security and integrations." onBack={onBack} />}
      refreshControl={refreshControl}>
      <View style={styles.stack}>
        <SearchField placeholder="Search settings" value={query} onChangeText={setQuery} />
        {state.failure ? <ErrorNotice error={state.failure} title="Some settings are unavailable" retained={!!state.data}
          busy={state.activity !== 'idle'} onRetry={refresh} /> : null}
        {state.activity === 'initial' ? <FeedbackNotice title="Checking optional settings…" tone="info" busy compact /> : null}
        {query.trim() ? matches.map(({ label, section, detail, destination }) => <SheetAction key={section + label}
          icon="search" label={label} hint={section + ' · ' + detail} onPress={() => {
            if (destination.type === 'editor') onEditor(destination.id, [...features]);
            else if (destination.type === 'section') onOpen(destination.id, [...features]);
            else onTokenSearch();
          }} />) : null}
        {(!query.trim() || !matches.length ? sections : []).map((section) => <Panel key={section.id} style={styles.stack}>
          <SheetAction icon={section.id === 'session' ? 'history' : section.id === 'security' ? 'lock' : section.id === 'notifications' ? 'mail' : section.id === 'financial' ? 'wallet' : section.id === 'reports' ? 'receipt' : 'info'} label={section.title} hint={query.trim() ? section.options.map(({ label }) => label).join(' · ') : section.summary}
            onPress={() => onOpen(section.id, [...features])} />
        </Panel>)}
        {!state.failure && !sections.length && !matches.length ? <FeedbackNotice title="No matching settings" message="Try searching for a section or a setting name."
          tone="info" variant="panel" actionLabel="Clear search" onAction={() => setQuery('')} /> : null}
      </View>
    </Screen>
  );
}

export function SettingsSection({ client, id, featureNames, onBack, onEdit, onTokenAccess }: {
  client: SettingsReadClient; id: SettingsSectionId; featureNames: string[]; onBack: () => void; onEdit: (id: SettingsEditorId) => void; onTokenAccess: () => void;
}) {
  const { colors } = useAppTheme();
  const [showPermissions, setShowPermissions] = useState(false);
  const section = settingsDirectory('', new Set(featureNames)).find((item) => item.id === id);
  const load = useCallback((signal: AbortSignal) => client.getSection(id, signal), [client, id]);
  const state = useLoadBoundary('settings-section:' + id, load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);

  if (id === 'ai' && showPermissions) return <AgentToolPermissionsView client={client} onBack={() => setShowPermissions(false)} />;
  if (id === 'appearance') return <AppearanceSettings onBack={onBack} />;

  return (
    <Screen header={<ScreenHeader eyebrow="Settings" title={section?.title ?? 'Settings'} description={section?.description ?? 'See what you can configure for your account.'} onBack={onBack} />}
      refreshControl={refreshControl}>
      <LoadBoundary state={state} loadingLabel="Loading settings" failureTitle="Settings unavailable" empty={!section?.options.length}
        emptyTitle="No options available" emptyMessage="This section does not have any available options." onRetry={refresh}>
        <View style={styles.stack}>
          {section?.options.map(({ label, field }) => {
            const value = field ? state.data?.[field] : undefined;
            const schedule = id === 'reports' && label === 'Scheduled budget report delivery' && typeof state.data?.dayOfMonth === 'number' && typeof state.data.runAt === 'string'
              ? 'Day ' + state.data.dayOfMonth + ' at ' + state.data.runAt.slice(0, 5) + (typeof state.data.timeZoneId === 'string' ? ' · ' + state.data.timeZoneId : '') : undefined;
            const detail = field === 'isSet' && typeof value === 'boolean' ? value ? 'Password set' : 'No password set'
              : typeof value === 'boolean' ? value ? 'On' : 'Off' : schedule;
            return <Panel key={label} style={styles.stack}>
              <Text style={[typography.contentHeading, { color: colors.text }]}>{label}</Text>
              {detail ? <Text style={[typography.body, { color: colors.muted }]}>{detail}</Text> : null}
            </Panel>;
          })}
          {id === 'access' ? <SheetAction icon="lock" label="Personal access tokens" onPress={onTokenAccess} /> : null}
          {id === 'notifications' ? <SheetAction icon="mail" label="Payslip and budget reminders" onPress={() => onEdit('payslipSchedule')} /> : null}
          {id === 'notifications' ? <SheetAction icon="mail" label="Email preferences" onPress={() => onEdit('email')} /> : null}
          {id === 'ai' ? <SheetAction icon="lock" label="Chat history" onPress={() => onEdit('chatRetention')} /> : null}
          {id === 'ai' ? <SheetAction icon="info" label="AI features" onPress={() => onEdit('aiFeatures')} /> : null}
          {id === 'ai' ? <SheetAction icon="lock" label="Chat tool permissions" onPress={() => setShowPermissions(true)} /> : null}
          {id === 'ai' ? <SheetAction icon="chat" label="Chat context" onPress={() => onEdit('chatContext')} /> : null}
          {id === 'ai' ? <SheetAction icon="check" label="Manual approval decision style" onPress={() => onEdit('chatWriteDecisions')} /> : null}
          {id === 'ai' ? <SheetAction icon="check" label="Chat write approval" onPress={() => onEdit('chatWriteApproval')} /> : null}
          {id === 'ai' ? <SheetAction icon="info" label="Public web search" onPress={() => onEdit('chatPublicWebSearch')} /> : null}
          {id === 'ai' ? <SheetAction icon="chat" label="Follow-ups during a response" onPress={() => onEdit('chatFollowUp')} /> : null}
          {id === 'ai' ? <SheetAction icon="history" label="When chat opens" onPress={() => onEdit('chatOpening')} /> : null}
          {id === 'ai' ? <SheetAction icon="microphone" label="After voice input" onPress={() => onEdit('chatDictation')} /> : null}
          {id === 'reports' || id === 'notifications' ? <SheetAction icon="mail" label="Budget report delivery schedule" onPress={() => onEdit('budgetDelivery')} /> : null}
          {id === 'reports' ? <SheetAction icon="receipt" label="Budget report options" onPress={() => onEdit('reportGeneration')} /> : null}
          {id === 'financial' ? <SheetAction icon="edit" label="Transaction preferences" onPress={() => onEdit('transactions')} /> : null}
          {(id !== 'notifications' && id !== 'financial' && id !== 'access' && id !== 'ai' && id !== 'reports') ? <Text style={[typography.caption, { color: colors.muted }]}>This screen shows settings without changing them.</Text> : null}
          <ActionButton label="Back to Settings" variant="secondary" onPress={onBack} />
        </View>
      </LoadBoundary>
    </Screen>
  );
}

const themeChoices: { value: ThemePreference; label: string }[] = [
  { value: 'system', label: 'Follow device' }, { value: 'light', label: 'Light' }, { value: 'dark', label: 'Dark' },
];

function AppearanceSettings({ onBack }: { onBack: () => void }) {
  const { preference, setThemePreference } = useAppTheme();
  const [open, setOpen] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState(false);
  const choose = async (value: ThemePreference) => {
    if (saving) return;
    setSaving(true);
    setError(false);
    setOpen(false);
    try { await setThemePreference(value); } catch { setError(true); } finally { setSaving(false); }
  };
  return <Screen header={<ScreenHeader eyebrow="Settings" title="Appearance" description="Choose light or dark mode, or follow your device." onBack={onBack} />}>
    <View style={styles.stack}>
      <SelectField label="Theme" value={themeChoices.find(({ value }) => value === preference)?.label ?? 'Follow device'}
        onPress={() => setOpen(true)} expanded={open} disabled={saving} />
      <FeedbackNotice title="Device appearance" message="Follow device uses the phone’s current theme and updates it live when your system setting changes."
        tone="info" variant="panel" />
      {error ? <FeedbackNotice title="Theme could not be saved" message="It’s active now but may not be restored when you reopen the app."
        actionLabel="Try again" onAction={() => { void choose(preference); }} /> : null}
    </View>
    <BottomSheet visible={open} title="Choose theme" onClose={() => setOpen(false)}>
      {themeChoices.map(({ value, label }) => <SelectablePanel key={value} label={value === 'system' ? 'System' : label}
        selected={value === preference} onPress={() => { void choose(value); }} />)}
    </BottomSheet>
  </Screen>;
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
