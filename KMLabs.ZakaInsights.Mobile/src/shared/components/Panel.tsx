import { ReactNode } from 'react';
import { StyleProp, StyleSheet, View, ViewStyle } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { radius, spacing } from '../../theme/layoutTokens';

interface PanelProps {
  children: ReactNode;
  variant?: 'default' | 'selected' | 'dashed';
  style?: StyleProp<ViewStyle>;
}

export function Panel({ children, variant = 'default', style }: PanelProps) {
  const { colors } = useAppTheme();

  return (
    <View style={[
      styles.panel,
      {
        backgroundColor: variant === 'selected' ? colors.surfaceRaised : colors.surface,
        borderColor: variant === 'selected' ? colors.border : colors.softBorder,
      },
      variant === 'dashed' && { borderColor: colors.border, borderStyle: 'dashed' },
      style,
    ]}>
      {children}
    </View>
  );
}

const styles = StyleSheet.create({
  panel: { borderRadius: radius.lg, borderWidth: 1, padding: spacing.lg },
});
