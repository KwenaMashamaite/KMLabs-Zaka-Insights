import { BackLink, SettingRow, SettingsGroup } from 'kmlabs.components.reactnative';
import { SettingsPanelFrame } from './SettingsPanelFrame';
import { settingsHelp } from './SettingsInformation';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import { toAppError } from '../../../shared/errors/errors';
import type { AppError } from '../../../shared/errors/AppError';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { SheetAction } from '../../../shared/components/SheetAction';
import { accessTokenState } from '../viewmodels/tokenDetails';
import { useFocusEffect, usePreventRemove } from '@react-navigation/native';
import * as Clipboard from 'expo-clipboard';
import { useCallback, useEffect, useRef, useState } from 'react';
import { AppState, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { SelectablePanel } from '../../../shared/components/SelectablePanel';
import { SelectField } from '../../../shared/components/SelectField';
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice } from '../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { PersonalAccessTokenClient } from '../services/PersonalAccessTokenClient';
import { buildTokenRequest, tokenScopes } from '../viewmodels/tokenDraft';
import type { AccessTokenScope, TokenLifetime } from '../viewmodels/tokenDraft';

const durations: { value: TokenLifetime; label: string }[] = [
  { value: 30, label: '30 days' }, { value: 90, label: '90 days' }, { value: 365, label: '1 year' }, { value: null, label: 'Never' },
];

export function PersonalAccessTokensView({ client, onBack }: { client: PersonalAccessTokenClient; onBack: () => void }) {
  const { colors } = useAppTheme();
  const [inspecting, setInspecting] = useState<number>();
  const [confirm, setConfirm] = useState<'replace' | 'remove'>();
  const [actionFailure, setActionFailure] = useState<AppError>();
  const [didReplace, setDidReplace] = useState(false);
  const [creating, setCreating] = useState(false);
  const [name, setName] = useState('');
  const [lifetime, setLifetime] = useState<TokenLifetime>(30);
  const [selected, setSelected] = useState<ReadonlySet<AccessTokenScope>>(new Set());
  const [picker, setPicker] = useState<'lifetime' | 'scopes'>();
  const [busy, setBusy] = useState(false);
  const [secret, setSecret] = useState<string>();
  const [copyState, setCopyState] = useState<'copied' | 'failed'>();
  const [failure, setFailure] = useState<AppError>();
  const request = useRef<AbortController | null>(null);
  const focus = useRef(false);
  const foreground = useRef(AppState.currentState !== 'background');
  const clearSecret = useCallback(() => { setSecret(undefined); setCopyState(undefined); }, []);
  useFocusEffect(useCallback(() => {
    focus.current = true;
    return () => { focus.current = false; clearSecret(); request.current?.abort(); };
  }, [clearSecret]));
  useEffect(() => {
    const subscription = AppState.addEventListener('change', (next) => {
      foreground.current = next === 'active';
      if (next !== 'active') clearSecret();
    });
    return () => subscription.remove();
  }, [clearSecret]);
  usePreventRemove(busy, () => {});
  const load = useCallback((signal: AbortSignal) => client.list(signal), [client]);
  const state = useLoadBoundary('personal-access-tokens', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const detailLoad = useCallback((signal: AbortSignal) => inspecting === undefined ? Promise.resolve(null) : client.get(inspecting, signal), [client, inspecting]);
  const detail = useLoadBoundary('access-token:' + (inspecting ?? 'none'), detailLoad);
  const detailRefresh = () => { void detail.refresh(); };
  const detailRefreshControl = useLoadRefreshControl(detail.activity, detailRefresh);
  const token = detail.data;
  const canCreate = !!buildTokenRequest(name, selected, lifetime);

  async function create() {
    const input = buildTokenRequest(name, selected, lifetime);
    if (request.current || !input) return;
    const active = new AbortController();
    request.current = active;
    setBusy(true);
    setFailure(undefined);
    try {
      setDidReplace(false);
      const issued = await client.create(input, active.signal);
      if (active.signal.aborted) return;
      state.updateData((rows) => [issued.token, ...rows.filter((token) => token.id !== issued.token.id)]);
      if (focus.current && foreground.current) setSecret(issued.secret);
      setCreating(false);
    } catch (cause) {
      if (!active.signal.aborted) setFailure(toAppError(cause));
    } finally {
      request.current = null;
      setBusy(false);
    }
  }

  async function mutate() {
    if (!confirm || !token || request.current) return;
    const active = new AbortController();
    request.current = active;
    setBusy(true);
    setActionFailure(undefined);
    try {
      if (confirm === 'replace') {
        const result = await client.replace(token.id, active.signal);
        if (active.signal.aborted) return;
        detail.updateData(() => result.token);
        state.updateData((rows) => rows.map((row) => row.id === result.token.id ? result.token : row));
        if (focus.current && foreground.current) {
          setDidReplace(true);
          setSecret(result.secret);
        }
      } else {
        await client.remove(token.id, active.signal);
        if (active.signal.aborted) return;
        state.updateData((rows) => rows.filter((row) => row.id !== token.id));
        setInspecting(undefined);
      }
      setConfirm(undefined);
      refresh();
    } catch (cause) {
      if (!active.signal.aborted) setActionFailure(toAppError(cause));
    } finally {
      request.current = null;
      setBusy(false);
    }
  }

  const back = inspecting !== undefined ? () => { clearSecret(); setInspecting(undefined); setActionFailure(undefined); } : onBack;
  const timestamp = (value?: string | null) => value && Number.isFinite(Date.parse(value))
    ? new Date(value).toLocaleString('en-ZA') : undefined;

  return <SettingsPanelFrame blocked={busy} title={creating ? 'Create access token' : inspecting !== undefined ? 'Access token details' : 'API access'}
    description={creating ? 'Set when the token expires and what budgets it can access.' : inspecting !== undefined ? 'Review the token’s permissions and expiry.' : 'Manage tokens that give integrations access to your budgets.'}
    icon="lock" information={settingsHelp.access} onBack={busy ? undefined : creating ? () => setCreating(false) : back}
    refresh={creating || busy ? undefined : inspecting !== undefined ? detail.refresh : state.refresh}
    refreshControl={creating || busy ? undefined : inspecting !== undefined ? detailRefreshControl : refreshControl}
    footer={creating ? <ConfirmationActions confirmLabel="Create token" confirmDisabled={!canCreate} busy={busy}
      onCancel={() => setCreating(false)} onConfirm={() => { void create(); }} /> : undefined}>
    {inspecting !== undefined && !busy ? <BackLink label="Back to access tokens" onPress={back} /> : null}
    <View style={{ gap: spacing.md }}>
      {creating ? <>
        <TextField label="Token name" placeholder="Name this integration" value={name} maxLength={100} disabled={busy} onChangeText={setName} />
        <SettingRow label="Expiration" information={settingsHelp.tokenExpiry} stacked><SelectField label="Expiration" value={durations.find(({ value }) => lifetime === value)?.label ?? '30 days'}
          onPress={() => setPicker('lifetime')} disabled={busy} /></SettingRow>
        <SettingRow label="Budget permissions" information={settingsHelp.tokenPermissions} stacked><SelectField label="Budget permissions" value={selected.size ? selected.size + ' selected' : 'Choose permissions'}
          onPress={() => setPicker('scopes')} disabled={busy} /></SettingRow>
        <FeedbackNotice title="Use the fewest permissions needed" message="You’ll be able to copy the secret only after creating this token." tone="info" />
        {failure ? <ErrorNotice error={failure} title="Couldn’t confirm token creation" detail="Your input is still here. Check the token list before trying again so you don’t create a duplicate." /> : null}
      </> : inspecting !== undefined ? <LoadBoundary state={detail} loadingLabel="Loading token details" failureTitle="Couldn’t load this token"
        empty={!token} emptyTitle="Token unavailable" emptyMessage="Return to your list to choose a token." onRetry={detailRefresh}>
        {token ? <View style={{ gap: spacing.md }}>
          <SettingsGroup title={token.name} description="Token information">
            {[
              ['Token prefix', token.tokenPrefix], ['State', accessTokenState(token)],
              ['Created', timestamp(token.createdAt) ?? 'Unavailable'], ['Last used', timestamp(token.lastUsedAt) ?? 'Never'],
              ['Expires', timestamp(token.expiresAt) ?? (token.expiresAt ? 'Unavailable' : 'Never')],
              ['Permissions', tokenScopes.filter(({ key }) => token[key]).map(({ label }) => label).join(' · ') || 'None'],
            ].map(([label, value]) => <View key={label} style={{ gap: spacing.xs }}>
              <Text style={[typography.caption, { color: colors.muted }]}>{label}</Text>
              <Text style={[typography.body, { color: colors.text }]}>{value}</Text>
            </View>)}
          </SettingsGroup>
          {!token.revokedAt ? <SheetAction icon="refresh" label="Revoke and replace" onPress={() => { if (!busy) { setActionFailure(undefined); setConfirm('replace'); } }} /> : null}
          <ActionButton label="Delete token" variant="danger" disabled={busy} onPress={() => { setActionFailure(undefined); setConfirm('remove'); }} />
        </View> : null}
      </LoadBoundary> : <>
        <ActionButton label="Create access token"  disabled={!state.data} onPress={() => {
          setName(''); setSelected(new Set()); setLifetime(30); setFailure(undefined); setCreating(true);
        }} />
        <LoadBoundary state={state} loadingLabel="Loading tokens" failureTitle="Couldn’t load tokens" empty={!state.data?.length}
          emptyTitle="No access tokens" emptyMessage="Create a token only when an integration needs API access." onRetry={refresh}>
          {state.data?.map((token) => <SettingsGroup key={token.id} title={token.name} description="Personal access token">
            <SheetAction icon="lock" label={token.name} hint={accessTokenState(token)} onPress={() => setInspecting(token.id)} />
            <Text style={[typography.caption, { color: colors.muted }]}>{token.tokenPrefix} · {token.revokedAt ? 'Revoked' : token.expiresAt ? 'Expires ' + token.expiresAt.slice(0, 10) : 'No expiry'}</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>{tokenScopes.filter(({ key }) => token[key]).map(({ label }) => label).join(' · ')}</Text>
          </SettingsGroup>)}
        </LoadBoundary>
      </>}
    </View>
    {picker ? <BottomSheet visible title={picker === 'lifetime' ? 'Expiration' : 'Budget permissions'} onClose={() => setPicker(undefined)}
      footer={<ActionButton label="Done" onPress={() => setPicker(undefined)} />}>
      {picker === 'lifetime' ? durations.map(({ label, value }) => <SelectablePanel key={label} label={label}
        selected={lifetime === value} onPress={() => { setLifetime(value); setPicker(undefined); }} />)
        : tokenScopes.map(({ key, label }) => <SelectablePanel key={key} label={label} selected={selected.has(key)} multiple onPress={() => {
          setSelected((previous) => { const next = new Set(previous); if (next.has(key)) next.delete(key); else next.add(key); return next; });
        }} />)}
    </BottomSheet> : null}
    {confirm && token ? <ConfirmationSheet visible title={confirm === 'replace' ? 'Revoke and replace?' : 'Delete access token?'}
      subtitle={token.name + ' · ' + token.tokenPrefix} confirmLabel={confirm === 'replace' ? 'Revoke and replace' : 'Delete token'}
      danger busy={busy} onCancel={() => { if (!request.current) setConfirm(undefined); }} onConfirm={() => { void mutate(); }}>
      <FeedbackNotice title={confirm === 'replace' ? 'This secret will stop working' : 'This permanently removes the token'}
        message={confirm === 'replace' ? 'Update integrations with the replacement secret. It can only be viewed once.'
          : 'Integrations using this token will lose access immediately.'} tone="warning" />
      {actionFailure ? <ErrorNotice error={actionFailure} title="Couldn’t confirm the action" detail="Check the token list before trying again." /> : null}
    </ConfirmationSheet> : null}
    {secret ? <BottomSheet visible title={didReplace ? 'Replacement token created' : 'Access token created'} onClose={clearSecret}
      footer={<ActionButton label="Done" onPress={clearSecret} />}>
      <FeedbackNotice title="Copy this secret now" message="It won’t be shown again after you leave this screen." tone="info" />
      <Text style={[typography.caption, { color: colors.text }]}>{secret}</Text>
      <ActionButton label="Copy token" variant="secondary" onPress={() => {
        void Clipboard.setStringAsync(secret).then((copied) => setCopyState(copied ? 'copied' : 'failed')).catch(() => setCopyState('failed'));
      }} />
      {copyState === 'copied' ? <FeedbackNotice title="Token copied" tone="success" /> : null}
      {copyState === 'failed' ? <FeedbackNotice title="Couldn’t copy the token" /> : null}
    </BottomSheet> : null}
  </SettingsPanelFrame>;
}
