import { SuccessFeedback } from '../../../../shared/feedback/SuccessFeedback';
import { ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { spacing } from '../../../../theme/layoutTokens';
import { VerificationFeedback } from '../../services/verificationCode';
import { VerificationCodeInput } from './VerificationCodeInput';

interface VerificationFormProps {
  length: number;
  code: string;
  onChangeCode: (value: string) => void;
  onVerify: () => void;
  verifyLabel: string;
  busy: boolean;
  verifying: boolean;
  canVerify: boolean;
  codeVerified: boolean;
  feedback?: VerificationFeedback;
  notice?: string;
  children: ReactNode;
}

export function VerificationForm({
  length, code, onChangeCode, onVerify, verifyLabel, busy, verifying, canVerify, codeVerified, feedback, notice, children,
}: VerificationFormProps) {
  return (
    <View style={styles.form}>
      <VerificationCodeInput
        length={length}
        value={code}
        onChangeText={onChangeCode}
        disabled={busy || codeVerified}
        invalid={!!feedback?.codeInvalid && !codeVerified}
      />
      {feedback ? <FeedbackNotice title={feedback.title} message={feedback.message} compact /> : null}
      {notice ? <SuccessFeedback title="New code requested" message={notice} /> : null}
      <ActionButton
        label={verifying ? 'Verifying…' : codeVerified ? 'Try again' : verifyLabel}
        busy={verifying}
        disabled={busy || !canVerify}
        onPress={onVerify}
      />
      {children}
    </View>
  );
}

const styles = StyleSheet.create({
  form: { gap: spacing.md, marginTop: spacing.xl },
});
