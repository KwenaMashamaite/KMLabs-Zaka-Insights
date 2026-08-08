import { TextInput } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';

interface OtpInputProps {
  colors: AppColors;
  styles: AuthStyles;
  value: string;
  onChangeText: (value: string) => void;
  length: number;
}

export function OtpInput({ colors, styles, value, onChangeText, length }: OtpInputProps) {
  return (
    <TextInput
      accessibilityLabel={`${length}-digit verification code`}
      autoFocus
      keyboardType="number-pad"
      maxLength={length}
      onChangeText={onChangeText}
      placeholder={'•'.repeat(length)}
      placeholderTextColor={colors.quiet}
      style={styles.otp}
      textContentType="oneTimeCode"
      value={value}
    />
  );
}
