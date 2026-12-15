import { ActivityIndicator, StyleSheet, Text, View } from 'react-native';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { SignOutPhase } from '../../viewmodels/SignOutConfirmationController';

interface SignOutConfirmationSheetProps {
  phase: SignOutPhase;
  onCancel: () => void;
  onConfirm: () => void;
}

export function SignOutConfirmationSheet({ phase, onCancel, onConfirm }: SignOutConfirmationSheetProps) {
  const { colors } = useAppTheme();
  const busy = phase === 'busy';
  const failed = phase === 'error';
  const title = busy ? 'Signing out...' : failed ? 'Could not sign out' : 'Sign out?';
  const subtitle = busy ? 'Please wait a moment.' : failed ? 'You are still signed in.' : 'You can sign back in at any time.';
  const noticeTitle = busy ? 'Ending your session' : failed ? 'Sign-out could not finish' : 'Your account stays intact';
  const noticeCopy = busy ? 'This usually takes a moment.' : failed
    ? 'Try again to complete signing out.'
    : 'Signing out ends this session. It does not delete statements, transactions, or plans.';
  const noticeColor = failed ? colors.error : colors.informationText;

  return (
    <ConfirmationSheet
      busy={busy}
      confirmLabel={failed ? 'Try again' : 'Sign out'}
      danger={!failed}
      hideActionsWhenBusy
      onCancel={onCancel}
      onConfirm={onConfirm}
      subtitle={subtitle}
      title={title}
      visible={phase !== 'closed'}
    >
      <View
        accessibilityLiveRegion="polite"
        style={[styles.notice, { backgroundColor: failed ? colors.errorSurface : colors.informationSurface }]}
      >
        {busy ? <ActivityIndicator color={noticeColor} /> : <ControlIcon name={failed ? 'alert' : 'info'} color={noticeColor} size={18} />}
        <View style={styles.copy}>
          <Text style={[styles.title, { color: noticeColor }]}>{noticeTitle}</Text>
          <Text style={[typography.caption, { color: noticeColor }]}>{noticeCopy}</Text>
        </View>
      </View>
    </ConfirmationSheet>
  );
}

const styles = StyleSheet.create({
  notice: {
    alignItems: 'flex-start',
    borderRadius: radius.md,
    flexDirection: 'row',
    gap: spacing.sm,
    padding: spacing.md,
  },
  copy: { flex: 1 },
  title: { ...typography.body, fontWeight: '800' },
});