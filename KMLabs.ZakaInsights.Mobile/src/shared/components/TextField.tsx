import { useSessionInteraction } from '../interaction/SessionActivity';
import { ReactNode, Ref, useState } from 'react';
import { StyleProp, StyleSheet, TextInput, TextInputProps, TextStyle } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { typography } from '../../theme/layoutTokens';
import { ControlIcon, ControlIconName } from './ControlIcon';
import { FieldFrame } from './FieldFrame';

interface TextFieldProps extends Omit<TextInputProps, 'style'> {
  label?: string;
  error?: string;
  disabled?: boolean;
  leadingIcon?: ControlIconName;
  trailing?: ReactNode;
  inputStyle?: StyleProp<TextStyle>;
  inputRef?: Ref<TextInput>;
}

export function TextField({
  label, error, disabled = false, leadingIcon, trailing, inputStyle, editable = true,
  onFocus, onBlur, onChangeText, onKeyPress, accessibilityLabel, multiline, inputRef, ...inputProps
}: TextFieldProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const [focused, setFocused] = useState(false);
  const unavailable = disabled || !editable;

  return (
    <FieldFrame disabled={unavailable} error={error} focused={focused} label={label}>
      {leadingIcon ? <ControlIcon name={leadingIcon} color={colors.muted} /> : null}
      <TextInput
        {...inputProps}
        ref={inputRef}
        accessibilityLabel={accessibilityLabel ?? label}
        accessibilityState={{ disabled: unavailable }}
        editable={!unavailable}
        multiline={multiline}
        onBlur={(event) => {
          setFocused(false);
          onBlur?.(event);
        }}
        onChangeText={(text) => { recordInteraction(); onChangeText?.(text); }}
        onKeyPress={(event) => { recordInteraction(); onKeyPress?.(event); }}
        onFocus={(event) => {
          setFocused(true);
          onFocus?.(event);
        }}
        placeholderTextColor={colors.quiet}
        style={[styles.input, { color: colors.text }, multiline && styles.multiline, inputStyle]}
      />
      {trailing}
    </FieldFrame>
  );
}

const styles = StyleSheet.create({
  input: { ...typography.input, flex: 1, minWidth: 0, paddingVertical: 10 },
  multiline: { minHeight: 80, textAlignVertical: 'top' },
});
