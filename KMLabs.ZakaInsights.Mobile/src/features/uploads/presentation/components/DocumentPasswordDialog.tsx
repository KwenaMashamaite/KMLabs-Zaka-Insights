import { ActionButton } from '../../../../shared/components/ActionButton';
import { useReducedMotion } from '../../../../shared/motion/useReducedMotion';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { ActivityIndicator, Modal, Pressable, Text, TextInput, View } from 'react-native';
import { IUploadsApiClient } from '../../services/IUploadsApiClient';
import { useDocumentPasswordViewModel } from '../../viewmodels/useDocumentPasswordViewModel';
import { UploadStyles } from '../uploadStyles';

interface DocumentPasswordDialogProps {
  client: IUploadsApiClient;
  required: boolean;
  allowCancel?: boolean;
  safeErrors?: boolean;
  visible: boolean;
  onCancel: () => void;
  onSaved: () => void;
  styles: UploadStyles;
}

export function DocumentPasswordDialog({ client, required, allowCancel = false, safeErrors = false, visible, onCancel, onSaved, styles }: DocumentPasswordDialogProps) {
  const reducedMotion = useReducedMotion();
  const { colors } = useAppTheme();
  const viewModel = useDocumentPasswordViewModel(client, required);

  const dismissible = (!required || allowCancel) && !viewModel.isSaving;

  const save = async () => {
    if (await viewModel.save()) {
      onSaved();
    }
  };

  return <Modal animationType={reducedMotion ? 'none' : 'fade'} onRequestClose={dismissible ? onCancel : () => undefined} transparent visible={visible}><Pressable onPress={dismissible ? onCancel : undefined} style={styles.modalBackdrop}><Pressable onPress={(event) => event.stopPropagation()} style={styles.passwordDialog}><View style={styles.passwordHeader}><Text style={styles.passwordEyebrow}>Document security</Text><Text style={styles.passwordTitle}>{required ? 'Set document password' : 'Reset document password'}</Text></View><View style={styles.passwordInfo}><Text style={styles.passwordInfoText}>This password protects all uploaded and generated documents. Keep it somewhere safe.</Text></View>{!required ? <><View style={styles.passwordField}><Text style={styles.passwordLabel}>Current password or one-time code</Text><TextInput autoCapitalize="none" autoCorrect={false} secureTextEntry onChangeText={viewModel.setCurrentPasswordOrOtp} style={styles.passwordInput} value={viewModel.currentPasswordOrOtp} /></View><View style={styles.passwordRecovery}><Text style={styles.passwordRecoveryCopy}>Forgot your current password?</Text><Pressable disabled={viewModel.isRequestingOtp} onPress={() => void viewModel.requestOtp()}>{viewModel.isRequestingOtp ? <ActivityIndicator animating color={colors.text} /> : null}<Text style={styles.passwordRecoveryButton}>{viewModel.isRequestingOtp ? 'Sending…' : 'Email one-time code'}</Text></Pressable></View>{viewModel.otpMessage ? <Text style={styles.passwordRecoveryCopy}>{viewModel.otpMessage}</Text> : null}</> : null}<View style={styles.passwordField}><Text style={styles.passwordLabel}>Password</Text><TextInput autoCapitalize="none" autoCorrect={false} secureTextEntry onChangeText={viewModel.setPassword} style={styles.passwordInput} value={viewModel.password} /></View><View style={styles.passwordField}><Text style={styles.passwordLabel}>Confirm password</Text><TextInput autoCapitalize="none" autoCorrect={false} secureTextEntry onChangeText={viewModel.setConfirmPassword} style={styles.passwordInput} value={viewModel.confirmPassword} /></View><Text style={styles.passwordRule}>Use at least 8 characters.</Text>{viewModel.error ? <Text style={styles.passwordError}>{safeErrors ? 'Couldn’t set the document password. Check your entries and try again.' : viewModel.error}</Text> : null}<Pressable disabled={!viewModel.canSave} onPress={() => void save()} style={[styles.passwordButton, !viewModel.canSave && styles.passwordButtonDisabled]}>{viewModel.isSaving ? <ActivityIndicator animating color={colors.actionText} /> : null}<Text style={[styles.passwordButtonText, !viewModel.canSave && styles.passwordButtonDisabledText]}>{viewModel.isSaving ? 'Saving…' : 'Save password'}</Text></Pressable>{allowCancel ? <ActionButton label="Cancel" variant="secondary" disabled={viewModel.isSaving} onPress={onCancel} /> : null}</Pressable></Pressable></Modal>;
}
