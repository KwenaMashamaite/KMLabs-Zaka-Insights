import { SuccessFeedback } from '../../../shared/feedback/SuccessFeedback';
import { ErrorNotice } from '../../../shared/feedback/ErrorNotice';
import type { AppError } from '../../../shared/errors/AppError';
import { ConfirmationSheet } from '../../../shared/components/ConfirmationSheet';
import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useRef, useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../shared/components/ActionButton';
import { BottomSheet } from '../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../shared/components/ConfirmationActions';
import { Panel } from '../../../shared/components/Panel';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';
import { SheetAction } from '../../../shared/components/SheetAction';
import { TextField } from '../../../shared/components/TextField';
import { FeedbackNotice, loadFailureCopy } from '../../../shared/feedback/FeedbackNotice';
import { StateText } from '../../../shared/feedback/StateText';
import { LoadBoundary } from '../../../shared/feedback/LoadBoundary';
import { classifyLoadFailure } from '../../../shared/feedback/LoadController';
import { useLoadBoundary } from '../../../shared/feedback/useLoadBoundary';
import { useLoadRefreshControl } from '../../../shared/feedback/useLoadRefreshControl';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';
import type { AuthProfile } from '../models/AuthApiTypes';
import type { UpdateProfileRequest } from '../models/UpdateProfileRequest';
import type { ProfileApiClient } from '../services/ProfileApiClient';
import { profileUpdate } from '../viewmodels/profileDraft';
import { useSignOutConfirmation } from './SignOutConfirmationProvider';

interface ProfileViewProps {
  client: ProfileApiClient;
  onBack?: () => void;
  onAccountDeleted: () => Promise<void>;
  onProfileSaved: (profile: AuthProfile) => void;
}

export function ProfileView({ client, onBack, onProfileSaved, onAccountDeleted }: ProfileViewProps) {
  const { colors } = useAppTheme();
  const signOut = useSignOutConfirmation();
  const load = useCallback((signal: AbortSignal) => client.getProfile(signal), [client]);
  const state = useLoadBoundary('profile', load);
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const [draft, setDraft] = useState<UpdateProfileRequest>();
  const [busy, setBusy] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string>();
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deleteFailed, setDeleteFailed] = useState<AppError>();
  const flight = useRef(false);
  usePreventRemove(busy, () => {});

  function close() {
    if (flight.current) return;
    setDraft(undefined);
    setError(undefined);
  }

  async function save() {
    const update = draft && profileUpdate(draft);
    if (!update || flight.current) return;
    flight.current = true;
    setBusy(true);
    setError(undefined);
    try {
      const answer = await client.updateProfile(update, new AbortController().signal);
      state.updateData(() => answer);
      onProfileSaved(answer);
      setDraft(undefined);
      setSaved(true);
    } catch (failure) {
      setError(loadFailureCopy(classifyLoadFailure(failure), false));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  async function deleteAccount() {
    if (flight.current) return;
    flight.current = true;
    setBusy(true);
    setDeleteFailed(undefined);
    try {
      await client.deleteAccount(new AbortController().signal);
      await onAccountDeleted();
    } catch (failure) {
      setDeleteFailed(classifyLoadFailure(failure));
    } finally {
      flight.current = false;
      setBusy(false);
    }
  }

  const profile = state.data;
  return (
    <Screen backdrop="home" header={<ScreenHeader title="Profile" description="View and manage your ZakaInsights profile and account." onBack={busy ? undefined : onBack} />}
      refreshControl={busy ? undefined : refreshControl} contentStyle={styles.content}>
      <View style={styles.content}>
        <View style={styles.stack}>
          {saved ? <SuccessFeedback title="Profile updated" onShown={() => setSaved(false)} /> : null}
          <LoadBoundary state={state} loadingLabel="Loading profile" failureTitle="Couldn’t load your profile" empty={!profile}
            emptyTitle="No profile available" emptyMessage="Refresh to check your profile." onRetry={refresh}>
            {profile ? <>
              <Panel style={styles.profileCard}>
                <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{profile.name} {profile.surname}</Text>
                <View style={styles.email}>
                  <Text style={[typography.caption, { color: colors.muted }]}>Email address</Text>
                  <Text style={[typography.body, { color: colors.text }]}>{profile.email}</Text>
                </View>
              </Panel>
              <SheetAction icon="edit" label="Edit profile" hint="Update your name and surname" onPress={() => {
                setDraft({ name: profile.name, surname: profile.surname });
                setError(undefined);
                setSaved(false);
              }} />
            </> : null}
          </LoadBoundary>
        </View>
        <View style={styles.actions}>
          {profile ? <ActionButton label="Delete account" variant="danger" disabled={busy} onPress={() => { setDeleteFailed(undefined); setDeleteOpen(true); }} /> : null}
          <ActionButton disabled={busy} label="Sign out" variant="secondary" onPress={signOut} />
        </View>
      </View>
      <ConfirmationSheet visible={deleteOpen} title="Delete your account?" subtitle="This can’t be undone."
        confirmLabel={deleteFailed ? 'Retry deletion' : 'Delete account'} danger busy={busy}
        onCancel={() => { if (!flight.current) setDeleteOpen(false); }} onConfirm={() => { void deleteAccount(); }}>
        <FeedbackNotice title="This permanently removes your ZakaInsights account"
          message="It removes account access and associated data, including imported bank records, budgets and savings data. Files you downloaded separately stay on your device."
          tone="warning" />
        {busy ? <StateText live>Deleting account…</StateText> : null}
        {deleteFailed ? <ErrorNotice error={deleteFailed} title="Couldn’t confirm deletion" detail="Check whether your account is still available before trying again." /> : null}
      </ConfirmationSheet>
      {draft && profile ? <BottomSheet visible title="Edit profile" subtitle="Your email address can’t be changed here."
        dismissible={!busy} onClose={close} footer={<SheetConfirmationAction confirmLabel="Save profile" confirmDisabled={!profileUpdate(draft)}
          busy={busy} onConfirm={() => void save()} />}>
        <TextField label="Name" autoCapitalize="words" value={draft.name} disabled={busy} onChangeText={(name) => setDraft({ ...draft, name })} />
        <TextField label="Surname" autoCapitalize="words" value={draft.surname} disabled={busy} onChangeText={(surname) => setDraft({ ...draft, surname })} />
        <TextField label="Email address" value={profile.email} editable={false} />
        {error ? <FeedbackNotice title="Couldn’t update your profile" message={error} /> : null}
      </BottomSheet> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  content: { flexGrow: 1 },
  stack: { gap: spacing.md },
  profileCard: { gap: spacing.md, minWidth: 0 },
  email: { gap: spacing.xs, minWidth: 0 },
  actions: { marginTop: 'auto', paddingTop: spacing.lg, gap: spacing.sm },
});
