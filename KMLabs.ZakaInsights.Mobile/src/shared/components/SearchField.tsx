import { TextInputProps } from 'react-native';
import { TextField } from './TextField';

interface SearchFieldProps extends Omit<TextInputProps, 'style'> {
  label?: string;
  appearance?: 'framed' | 'embedded';
  error?: string;
  disabled?: boolean;
}

export function SearchField({ label, accessibilityLabel, ...props }: SearchFieldProps) {
  return (
    <TextField
      {...props}
      accessibilityLabel={accessibilityLabel ?? label ?? 'Search'}
      autoCapitalize="none"
      autoCorrect={false}
      label={label}
      leadingIcon="search"
    />
  );
}
