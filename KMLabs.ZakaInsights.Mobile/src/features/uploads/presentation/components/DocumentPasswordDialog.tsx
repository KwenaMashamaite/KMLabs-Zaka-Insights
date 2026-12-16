import { SheetActionFooter } from '../../../../shared/components/SheetActionFooter';
import { useRef } from 'react';
import { Keyboard, StyleSheet, Text, TextInput, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { TextField } from '../../../../shared/components/TextField';
import { Toggle } from '../../../../shared/components/Toggle';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { IUploadsApiClient } from '../../services/IUploadsApiClient';
import { useDocumentPasswordViewModel } from '../../viewmodels/useDocumentPasswordViewModel';

interface DocumentPasswordDialogProps {
  client: IUploadsApiClient;
  required: boolean;
  visible: boolean;
  onCancel: () => void;
  onSaved: () => void;
}

export function DocumentPasswordDialog({ client, required, visible, onCancel, onSaved }: DocumentPasswordDialogProps) {
  const { colors } = useAppTheme();
  const model = useDocumentPasswordViewModel(client, required);
  const confirmation = useRef<TextInput>(null);
  const busy = model.activity !== null;

  async function save() {
    Keyboard.dismiss();
    if (await model.save()) onSaved();
  }

  const secure = { secureTextEntry: true, autoCorrect: false, autoCapitalize: 'none' as const, autoComplete: 'off' as const,
    importantForAutofill: 'no' as const, disabled: busy };

  return (
    <BottomSheet visible={visible} title={required ? 'Set a PDF password' : 'Reset document password'}
      eyebrow="Document security" subtitle="This password is separate from your sign-in password."
      onClose={onCancel} dismissible={!busy}
      footer={<SheetActionFooter>
        <ActionButton label="Cancel" variant="secondary" onPress={onCancel} disabled={busy} />
        <ActionButton label={model.activity === 'saving' ? 'Saving…' : 'Save password'}
          disabled={!model.canSave} busy={model.activity === 'saving'} onPress={() => { void save(); }} />
      </SheetActionFooter>}>
      <View style={styles.stack}>
        <FeedbackNotice title="Use at least 8 characters" message="You’ll need this password to open protected documents. Keep it somewhere safe." tone="info" />
        {!required ? (
          <>
            <TextField {...secure} label="Current password or one-time code" value={model.current} onChangeText={model.setCurrent} />
            <ActionButton label="Email one-time code" variant="secondary" disabled={busy} busy={model.activity === 'requesting-code'}
              onPress={() => { void model.requestOtp(); }} />
            {model.otpSent ? <FeedbackNotice title="One-time code sent" message="Check the email address on your account." tone="success" compact /> : null}
          </>
        ) : null}
        <TextField {...secure} label="New password" placeholder="At least 8 characters" value={model.password}
          error={model.password ? model.validation.password : undefined} onChangeText={model.setPassword}
          returnKeyType="next" onSubmitEditing={() => confirmation.current?.focus()} />
        <TextField {...secure} label="Confirm password" placeholder="Enter it again" value={model.confirmation}
          error={model.confirmation ? model.validation.confirmation : undefined} onChangeText={model.setConfirmation}
          inputRef={confirmation} returnKeyType="done" onSubmitEditing={() => { if (model.canSave) void save(); }} />
        {!required ? <>
          <View style={styles.row}>
            <Text style={[typography.body, styles.fill, { color: colors.text }]}>Reprotect existing uploads</Text>
            <Toggle accessibilityLabel="Reprotect existing uploads" value={model.reprotect} onValueChange={model.setReprotect} disabled={busy} />
          </View>
          <FeedbackNotice title={model.reprotect ? 'Update retained uploads' : 'Keep previous uploads unchanged'}
            message={model.reprotect ? 'The app will try to apply the new password to eligible retained uploads. Copies you downloaded separately do not change.'
              : 'Existing retained uploads keep their previous protection. Keep the old password if you still need it.'} tone="info" compact />
        </> : null}
        {model.error ? <FeedbackNotice title={model.error} compact /> : null}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  fill: { flex: 1 },
});
