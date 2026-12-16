import { CodeInput } from 'kmlabs.components.reactnative';

export function VerificationCodeInput({ length, value, onChangeText, disabled, invalid, autoFocus = true }: {
  length: number;
  value: string;
  onChangeText: (value: string) => void;
  disabled: boolean;
  invalid: boolean;
  autoFocus?: boolean;
}) {
  return <CodeInput length={length} value={value} onChange={onChangeText} autoFocus={autoFocus}
    disabled={disabled} invalid={invalid} variant="outlined" label="Verification code"
    accessibilityLabel={`${length}-digit verification code`} />;
}
