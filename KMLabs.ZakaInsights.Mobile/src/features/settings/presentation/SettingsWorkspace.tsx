import { SuccessToastScope } from '../../../shared/feedback/SuccessToastScope';
import { useWorkspacePosition } from '../../../application/navigation/useWorkspacePosition';
import { useCallback, useMemo, useRef, useState } from 'react';
import { BackLink, SegmentedControl, SettingRow, SettingsLayout, SettingsNotice, type NavigationTabOption } from 'kmlabs.components.reactnative';
import { AppArtwork } from '../../../shared/components/AppArtwork';
import { PanelTabs } from '../../../shared/components/PanelTabs';
import { useFocusedBack } from '../../../shared/navigation/useFocusedBack';
import { settingsBackTarget, type SettingsReturnPoint } from '../viewmodels/settingsBack';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import type { ThemePreference } from '../../../theme/themePreference';
import type { IUploadsApiClient } from '../../uploads/services/IUploadsApiClient';
import type { SettingsEditorDefinition } from '../models/SettingsEditorDefinition';
import type { SettingsReadClient } from '../services/SettingsReadClient';
import type { PersonalAccessTokenClient } from '../services/PersonalAccessTokenClient';
import { reportSectionPreferences } from '../viewmodels/reportPreferences';
import { settingsEditors, type SettingsEditorId } from '../viewmodels/settingsEditors';
import { searchIndividualSettings } from '../viewmodels/settingsSearch';
import { SettingsEditor } from './SettingsEditor';
import { SettingsPanelContext, SettingsPanelFrame } from './SettingsPanelFrame';
import { settingsHelp } from './SettingsInformation';
import { AppTimeoutSettings } from './AppTimeoutSettings';
import type { FinancialChatClient } from '../../chat/services/FinancialChatClient';
import { ChatHistoryDeletionSettings } from './ChatHistoryDeletionSettings';
import { ChatActivitySettings } from './ChatActivitySettings';
import { DocumentSecurityView } from './DocumentSecurityView';
import { AgentToolPermissionsView } from './AgentToolPermissionsView';
import { PersonalAccessTokensView } from './PersonalAccessTokensView';
import { settingsPanels, settingsPanelFor, type SettingsPanel, type SettingsSelection } from '../viewmodels/settingsPanels';

type Props = {
  client: SettingsReadClient;
  chatClient: FinancialChatClient;
  passwordClient: IUploadsApiClient;
  tokenClient: PersonalAccessTokenClient;
  initialSelection?: SettingsSelection;
};
const noFeatures = new Set<string>();
const themeChoices: { value: ThemePreference; label: string }[] = [
  { value: 'system', label: 'System' }, { value: 'light', label: 'Light' }, { value: 'dark', label: 'Dark' },
];

export function SettingsWorkspace({ client, chatClient, passwordClient, tokenClient, initialSelection }: Props) {
  const [selection, select] = useWorkspacePosition<SettingsSelection>('settingsSelection', initialSelection ?? { panel: 'general', child: 'appearance' });
  const [blocked, setBlocked] = useState(false);
  const [query, setQuery] = useWorkspacePosition('settingsSearch', '');
  const [backTrail, setBackTrail] = useWorkspacePosition<SettingsReturnPoint[]>('settingsBack', []);
  const openChild = (next: SettingsSelection) => {
    if (blocked) return;
    setBackTrail((previous) => [...previous, { selection, query }]);
    select(next);
    setQuery('');
  };
  const choosePeer = (next: SettingsSelection) => {
    if (blocked) return;
    setBackTrail([]);
    select(next);
  };
  const backTarget = settingsBackTarget(query, backTrail);
  const goBack = () => {
    if (blocked) return;
    if (backTarget.kind === 'clearSearch') setQuery('');
    else if (backTarget.kind === 'restore') {
      select(backTarget.parent.selection);
      setQuery(backTarget.parent.query);
      setBackTrail((previous) => previous.slice(0, -1));
    }
  };
  useFocusedBack(blocked || backTarget.kind !== 'workspace' ? goBack : undefined);
  const [refreshing, setRefreshing] = useState(false);
  const active = useRef(new Set<() => Promise<unknown>>());
  const inFlight = useRef(false);
  const register = useCallback((refresh: () => Promise<unknown>) => {
    active.current.add(refresh);
    return () => { active.current.delete(refresh); };
  }, []);
  const panelContext = useMemo(() => ({ register, setBlocked }), [register]);
  const load = useCallback((signal: AbortSignal) => client.getAvailability(signal), [client]);
  const availability = useLoadBoundary('settings-availability', load);
  const features = availability.data ?? noFeatures;
  const { colors } = useAppTheme();
  const { panel, child } = selection;
  const results = searchIndividualSettings(query, features).map((entry) => ({
    ...entry, title: entry.label, category: entry.section, description: entry.detail,
  }));
  const refresh = async () => {
    if (inFlight.current) return;
    inFlight.current = true;
    setRefreshing(true);
    try { await Promise.allSettled([availability.refresh(), ...[...active.current].map((run) => run())]); }
    finally { inFlight.current = false; setRefreshing(false); }
  };
  const definitionFor = (id: SettingsEditorId): SettingsEditorDefinition =>
    id === 'reportSections' ? reportSectionPreferences(features.has('AdvancedBudgetReports')) : settingsEditors[id];
  const guidanceFor = (id: SettingsSelection['child']): NavigationTabOption<string>['panel'] => {
    const editor = id === 'history' && features.has('PersistentChatHistory') ? 'chatRetention' : id;
    if (!(editor in settingsEditors)) return undefined;
    const notice = definitionFor(editor as SettingsEditorId).notice;
    if (!notice?.length) return undefined;
    return { tone: 'info', message: notice.join(' '), palette: {
      backgroundColor: colors.feedback.info.surface, borderColor: colors.feedback.info.border, color: colors.feedback.info.foreground,
    } };
  };
  const editors = settingsPanels[panel].options.map((option) => ({ ...option, panel: guidanceFor(option.value) }));
  const show = (id: SettingsEditorId) => {
    const definition = definitionFor(id);
    return <SettingsEditor key={id} client={client} definition={definition} onBack={goBack}
      additionalSettings={id === 'aiFeatures' ? <ChatActivitySettings /> : undefined} onReportSections={id === 'reportGeneration'
      ? () => openChild({ panel: 'reports', child: 'reportSections' }) : undefined} />;
  };

  return <SettingsPanelContext.Provider value={panelContext}>
    <SuccessToastScope><SettingsLayout tabAppearance="unfilled" screen={{ title: 'Settings', subtitle: 'Tune how ZakaInsights works for you.',
      description: 'Configure application behaviour and preferences.',
      onRefresh: query.trim() ? undefined : () => void refresh(), refreshing }}
      query={query} results={results} onSearch={(value) => { if (!blocked) setQuery(value); }}
      onSelect={({ destination }) => openChild(settingsPanelFor(destination))}
      afterHeading={!blocked && backTarget.kind !== 'workspace' ? <BackLink label="Back" onPress={goBack} /> : undefined}
      panels={{ options: Object.entries(settingsPanels).map(([value, item]) => ({ value: value as SettingsPanel, label: item.label,
        panel: item.options.length === 1 ? guidanceFor(item.options[0].value) : undefined,
        renderIcon: (_color: string, size: number) => <AppArtwork name={item.icon} size={size} /> })),
        value: panel, onChange: (value) => choosePeer({ panel: value, child: settingsPanels[value].options[0].value }) }}>
      {editors.length > 1 ? <PanelTabs label="Settings subsections" level="nested" options={editors} value={child}
        onChange={(value) => choosePeer({ panel, child: value })} /> : null}
      {availability.failure ? <ErrorNotice error={availability.failure} title="Some settings are unavailable"
        retained={!!availability.data} busy={refreshing} onRetry={() => void refresh()} /> : null}
      {child === 'appearance' ? <AppearanceSettings /> : child === 'session' ? <AppTimeoutSettings onBack={goBack} />
        : child === 'security' ? <DocumentSecurityView client={passwordClient} onBack={goBack} />
        : child === 'access' ? <PersonalAccessTokensView client={tokenClient} onBack={goBack} />
        : child === 'permissions' ? <AgentToolPermissionsView client={client} onBack={goBack} />
        : child === 'history' && !features.has('PersistentChatHistory') ? <SettingsPanelFrame title="Chat history"
          description="Choose how long to keep saved chats." icon="clock">
          <SettingsNotice text="Chat history preferences are unavailable." />
        </SettingsPanelFrame> : child === 'history' ? <>{show('chatRetention')}<ChatHistoryDeletionSettings client={chatClient} /></> : show(child)}
    </SettingsLayout></SuccessToastScope>
  </SettingsPanelContext.Provider>;
}

function AppearanceSettings() {
  const { preference, setThemePreference } = useAppTheme();
  const [saving, setSaving] = useState(false);
  const [failure, setFailure] = useState('');
  const choose = async (value: ThemePreference) => {
    if (saving) return;
    setSaving(true);
    setFailure('');
    try { await setThemePreference(value); }
    catch { setFailure('The theme preference could not be saved. Please try again.'); }
    finally { setSaving(false); }
  };
  return <SettingsPanelFrame description="Choose how ZakaInsights looks on this device." icon="sliders" title="Appearance"
    blocked={saving} status={saving ? 'Saving…' : undefined}>
    <SettingsNotice error text={failure} />
    <SettingRow label="Theme" hint="System follows your device appearance and updates when it changes." information={settingsHelp.appearance} stacked>
      <SegmentedControl disabled={saving} options={themeChoices} value={preference} onChange={(value) => void choose(value)} />
    </SettingRow>
  </SettingsPanelFrame>;
}
