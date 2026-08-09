import { useState } from 'react';
import { StyleProp, Text, TextInput, View, ViewStyle } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { AuthStyles } from '../authStyles';

interface AuthFieldProps {
  colors: AppColors;
  styles: AuthStyles;
  label: string;
  value: string;
  onChangeText: (value: string) => void;
  placeholder?: string;
  secureTextEntry?: boolean;
  isVisible?: boolean;
  onToggleVisibility?: () => void;
  keyboardType?: 'default' | 'email-address';
  autoCapitalize?: 'none' | 'sentences' | 'words';
  containerStyle?: StyleProp<ViewStyle>;
}

export function AuthField({
  colors,
  styles,
  label,
  value,
  onChangeText,
  placeholder,
  secureTextEntry = false,
  isVisible = false,
  onToggleVisibility,
  keyboardType = 'default',
  autoCapitalize = 'sentences',
  containerStyle,
}: AuthFieldProps) {
  const [isFocused, setIsFocused] = useState(false);

  return (
    <View style={[styles.fieldGroup, containerStyle]}>
      <Text style={styles.fieldLabel}>{label}</Text>
      <View style={[styles.fieldShell, isFocused && styles.fieldShellFocused]}>
        <TextInput
          autoCapitalize={autoCapitalize}
          autoCorrect={false}
          keyboardType={keyboardType}
          onBlur={() => setIsFocused(false)}
          onChangeText={onChangeText}
          onFocus={() => setIsFocused(true)}
          placeholder={placeholder}
          placeholderTextColor={colors.quiet}
          secureTextEntry={secureTextEntry && !isVisible}
          style={styles.fieldInput}
          value={value}
        />
        {onToggleVisibility ? (
          <Text accessibilityRole="button" onPress={onToggleVisibility} style={styles.fieldAction}>
            {isVisible ? 'HIDE' : 'SHOW'}
          </Text>
        ) : null}
      </View>
    </View>
  );
}
