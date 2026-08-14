import { Modal, Pressable, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { AppColors } from '../../../../theme/appTheme';

interface SignOutConfirmationModalProps {
  visible: boolean;
  onCancel: () => void;
  onConfirm: () => void;
}

export function SignOutConfirmationModal({ onCancel, onConfirm, visible }: SignOutConfirmationModalProps) {
  const { colors } = useAppTheme();
  const styles = createStyles(colors);

  return (
    <Modal animationType="fade" onRequestClose={onCancel} statusBarTranslucent transparent visible={visible}>
      <Pressable onPress={onCancel} style={styles.backdrop}>
        <Pressable onPress={(event) => event.stopPropagation()} style={styles.card}>
          <Text style={styles.eyebrow}>ACCOUNT</Text>
          <Text style={styles.title}>Sign out?</Text>
          <Text style={styles.copy}>You will need to sign in again to access your account.</Text>
          <View style={styles.actions}>
            <Pressable onPress={onCancel} style={({ pressed }) => [styles.button, styles.cancelButton, pressed && styles.buttonPressed]}>
              <Text style={styles.cancelText}>Cancel</Text>
            </Pressable>
            <Pressable onPress={onConfirm} style={({ pressed }) => [styles.button, styles.signOutButton, pressed && styles.buttonPressed]}>
              <Text style={styles.signOutText}>Sign out</Text>
            </Pressable>
          </View>
        </Pressable>
      </Pressable>
    </Modal>
  );
}

function createStyles(colors: AppColors) {
  return StyleSheet.create({
    backdrop: { alignItems: 'center', backgroundColor: 'rgba(0, 0, 0, 0.72)', flex: 1, justifyContent: 'center' },
    card: { backgroundColor: colors.surface, borderColor: colors.softBorder, borderRadius: 18, borderWidth: 1, marginHorizontal: 20, padding: 18, width: '88%' },
    eyebrow: { color: colors.muted, fontSize: 10, fontWeight: '900', letterSpacing: 1.2 },
    title: { color: colors.text, fontSize: 19, fontWeight: '900', marginTop: 6 },
    copy: { color: colors.muted, fontSize: 12, lineHeight: 18, marginTop: 8 },
    actions: { flexDirection: 'row', gap: 10, marginTop: 24 },
    button: { alignItems: 'center', borderRadius: 11, flex: 1, justifyContent: 'center', minHeight: 49, paddingHorizontal: 12 },
    cancelButton: { backgroundColor: colors.surface, borderColor: colors.softBorder, borderWidth: 1 },
    signOutButton: { backgroundColor: colors.errorSurface, borderColor: colors.error, borderWidth: 1 },
    cancelText: { color: colors.text, fontSize: 12, fontWeight: '900' },
    signOutText: { color: colors.error, fontSize: 12, fontWeight: '900' },
    buttonPressed: { opacity: 0.7 },
  });
}
