import { Text } from 'react-native';
import { AuthStyles } from '../authStyles';

interface AuthMessageProps {
  styles: AuthStyles;
  message?: string;
  type: 'error' | 'notice';
}

export function AuthMessage({ styles, message, type }: AuthMessageProps) {
  if (!message) {
    return null;
  }

  return (
    <Text style={[styles.message, type === 'error' ? styles.errorMessage : styles.noticeMessage, styles.messageText, type === 'error' ? styles.errorText : styles.noticeText]}>
      {message}
    </Text>
  );
}
