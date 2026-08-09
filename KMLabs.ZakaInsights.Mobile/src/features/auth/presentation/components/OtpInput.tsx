import { Text, TextInput, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';

interface OtpInputProps {
  colors: AppColors;
  styles: AuthStyles;
  value: string;
  onChangeText: (value: string) => void;
  length: number;
}

export function OtpInput({ styles, value, onChangeText, length }: OtpInputProps) {
  return (
    <View style={styles.otpRow}>
      {Array.from({ length }, (_, index) => (
        <View accessibilityLabel={`Code digit ${index + 1}`} key={index} style={styles.otpCell}>
          <Text style={styles.otpCellText}>{value[index] ?? ''}</Text>
        </View>
      ))}
      <TextInput
        accessibilityLabel={`${length}-digit verification code`}
        autoFocus
        keyboardType="number-pad"
        maxLength={length}
        onChangeText={onChangeText}
        style={styles.otpTextInput}
        textContentType="oneTimeCode"
        value={value}
      />
    </View>
  );
}
