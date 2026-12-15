import { StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { AppColors } from '../../../../theme/appTheme';
import { radius, spacing } from '../../../../theme/layoutTokens';
import { AuthStyles } from '../authStyles';
import { LoginHeader } from './LoginHeader';

interface VerificationHeaderProps {
  colors: AppColors;
  styles: AuthStyles;
  title: string;
  subtitle: string;
  onBack: () => void;
  busy: boolean;
}

export function VerificationHeader({ colors, styles, title, subtitle, onBack, busy }: VerificationHeaderProps) {
  return (
    <>
      <LoginHeader colors={colors} onBack={onBack} disabled={busy} />
      <View style={[local.icon, { backgroundColor: colors.informationSurface }]}>
        <ControlIcon name="mail" color={colors.informationText} />
      </View>
      <Text accessibilityRole="header" style={styles.title}>{title}</Text>
      <Text style={styles.subtitle}>{subtitle}</Text>
    </>
  );
}

const local = StyleSheet.create({
  icon: { alignItems: 'center', borderRadius: radius.sm, height: 36, justifyContent: 'center', width: 36 },
});
