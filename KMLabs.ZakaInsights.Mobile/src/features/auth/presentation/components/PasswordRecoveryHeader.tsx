import { StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { AppColors } from '../../../../theme/appTheme';
import { radius, spacing } from '../../../../theme/layoutTokens';
import { AuthStyles } from '../authStyles';
import { LoginHeader } from './LoginHeader';

interface PasswordRecoveryHeaderProps {
  colors: AppColors;
  styles: AuthStyles;
  title: string;
  subtitle: string;
  icon: 'lock' | 'mail' | 'check';
  onBack: () => void;
  busy: boolean;
}

export function PasswordRecoveryHeader({ colors, styles, title, subtitle, icon, onBack, busy }: PasswordRecoveryHeaderProps) {
  const success = icon === 'check';

  return (
    <>
      <LoginHeader colors={colors} onBack={onBack} disabled={busy} />
      <View style={[local.icon, { backgroundColor: success ? colors.noticeSurface : colors.informationSurface }]}>
        <ControlIcon name={icon} color={success ? colors.positive : colors.informationText} />
      </View>
      <Text accessibilityRole="header" style={styles.title}>{title}</Text>
      <Text style={styles.subtitle}>{subtitle}</Text>
    </>
  );
}

const local = StyleSheet.create({
  icon: { alignItems: 'center', borderRadius: radius.sm, height: 36, justifyContent: 'center', width: 36, marginTop: spacing.xs },
});
