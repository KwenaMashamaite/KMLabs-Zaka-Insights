import { Pressable, Text, View } from 'react-native';
import { AuthStyles } from '../authStyles';

interface BiometricSignInToggleProps {
  label: string;
  selected: boolean;
  onToggle: () => void;
  styles: AuthStyles;
}

export function BiometricSignInToggle({ label, selected, onToggle, styles }: BiometricSignInToggleProps) {
  return (
    <Pressable
      accessibilityLabel={`Use ${label} for future sign-ins`}
      accessibilityRole="checkbox"
      accessibilityState={{ checked: selected }}
      onPress={onToggle}
      style={styles.biometricOption}
    >
      <View style={[styles.biometricCheckbox, selected && styles.biometricCheckboxSelected]}>
        {selected ? <Text style={styles.biometricCheckboxText}>✓</Text> : null}
      </View>
      <View style={styles.biometricCopy}>
        <Text style={styles.biometricTitle}>Use {label} for future sign-ins</Text>
        <Text style={styles.biometricSubtitle}>Protected by your phone's screen lock.</Text>
      </View>
    </Pressable>
  );
}
