import { useFocusEffect, usePreventRemove } from '@react-navigation/native';
import * as Clipboard from 'expo-clipboard';
import { useCallback, useEffect, useRef, useState } from 'react';
import { AppState, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { ConfirmationActions } from '../../../shared/components/ConfirmationActions';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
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
  const [creating, setCreating] = useState(false);
  const [name, setName] = useState('');
  const [lifetime, setLifetime] = useState<TokenLifetime>(30);
  const [selected, setSelected] = useState<ReadonlySet<AccessTokenScope>>(new Set());
  const [picker, setPicker] = useState<'lifetime' | 'scopes'>();
  const [busy, setBusy] = useState(false);
  const [secret, setSecret] = useState<string>();
  const [copyState, setCopyState] = useState<'copied' | 'failed'>();
  const [failure, setFailure] = useState(false);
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
  const canCreate = !!buildTokenRequest(name, selected, lifetime);

  async function create() {
    const input = buildTokenRequest(name, selected, lifetime);
    if (request.current || !input) return;
    const active = new AbortController();
    request.current = active;
    setBusy(true);
    setFailure(false);
    try {
      const issued = await client.create(input, active.signal);
      if (active.signal.aborted) return;
      state.updateData((rows) => [issued.token, ...rows.filter((token) => token.id !== issued.token.id)]);
      if (focus.current && foreground.current) setSecret(issued.secret);
      setCreating(false);
    } catch {
      if (!active.signal.aborted) setFailure(true);
    } finally {
      request.current = null;
      if (!active.signal.aborted) setBusy(false);
    }
  }

  return <Screen header={<ScreenHeader eyebrow="Settings" title={creating ? 'Create access token' : 'API access'}
    subtitle={creating ? 'Set the expiration and budget permissions' : 'Manage scoped tokens for integrations'} onBack={busy ? undefined : creating ? () => setCreating(false) : onBack} />}
    refreshControl={creating ? undefined : refreshControl}
    footer={creating ? <ConfirmationActions confirmLabel="Create token" confirmDisabled={!canCreate} busy={busy}
      onCancel={() => setCreating(false)} onConfirm={() => { void create(); }} /> : undefined}>
    <View style={{ gap: spacing.md }}>
      {creating ? <>
        <TextField label="Token name" placeholder="Name this integration" value={name} maxLength={100} disabled={busy} onChangeText={setName} />
        <SelectField label="Expiration" value={durations.find(({ value }) => lifetime === value)?.label ?? '30 days'}
          onPress={() => setPicker('lifetime')} disabled={busy} />
        <SelectField label="Budget permissions" value={selected.size ? selected.size + ' selected' : 'Choose permissions'}
          onPress={() => setPicker('scopes')} disabled={busy} />
        <FeedbackNotice title="Use the fewest permissions needed" message="You’ll be able to copy the secret only after creating this token." tone="info" />
        {failure ? <FeedbackNotice title="Couldn’t confirm token creation" message="Your input is still here. Check the token list before trying again so you don’t create a duplicate." /> : null}
      </> : <>
        <ActionButton label="Create access token" disabled={!state.data} onPress={() => {
          setName(''); setSelected(new Set()); setLifetime(30); setFailure(false); setCreating(true);
        }} />
        <LoadBoundary state={state} loadingLabel="Loading tokens" failureTitle="Couldn’t load tokens" empty={!state.data?.length}
          emptyTitle="No access tokens" emptyMessage="Create a token only when an integration needs API access." onRetry={refresh}>
          {state.data?.map((token) => <Panel key={token.id} style={{ gap: spacing.xs }}>
            <Text style={[typography.contentHeading, { color: colors.text }]}>{token.name}</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>{token.tokenPrefix} · {token.revokedAt ? 'Revoked' : token.expiresAt ? 'Expires ' + token.expiresAt.slice(0, 10) : 'No expiry'}</Text>
            <Text style={[typography.caption, { color: colors.muted }]}>{tokenScopes.filter(({ key }) => token[key]).map(({ label }) => label).join(' · ')}</Text>
          </Panel>)}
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
    {secret ? <BottomSheet visible title="Access token created" onClose={clearSecret}
      footer={<ActionButton label="Done" onPress={clearSecret} />}>
      <FeedbackNotice title="Copy this secret now" message="It won’t be shown again after you leave this screen." tone="info" />
      <Text style={[typography.caption, { color: colors.text }]}>{secret}</Text>
      <ActionButton label="Copy token" variant="secondary" onPress={() => {
        void Clipboard.setStringAsync(secret).then((copied) => setCopyState(copied ? 'copied' : 'failed')).catch(() => setCopyState('failed'));
      }} />
      {copyState === 'copied' ? <FeedbackNotice title="Token copied" tone="success" /> : null}
      {copyState === 'failed' ? <FeedbackNotice title="Couldn’t copy the token" /> : null}
    </BottomSheet> : null}
  </Screen>;
}
