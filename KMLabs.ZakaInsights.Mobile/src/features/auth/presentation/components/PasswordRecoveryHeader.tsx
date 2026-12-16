import { StyleSheet, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { AppColors } from '../../../../theme/appTheme';
import { radius, spacing } from '../../../../theme/layoutTokens';
import { ScreenHeading } from '../../../../shared/components/ScreenHeading';
import { LoginHeader } from './LoginHeader';

interface PasswordRecoveryHeaderProps {
  colors: AppColors;
  title: string;
  description: string;
  icon: 'lock' | 'mail' | 'check';
  onBack: () => void;
  busy: boolean;
}

export function PasswordRecoveryHeader({ colors, title, description, icon, onBack, busy }: PasswordRecoveryHeaderProps) {
  const success = icon === 'check';

  return (
    <>
      <LoginHeader colors={colors} onBack={onBack} disabled={busy} />
      <View style={[local.icon, { backgroundColor: success ? colors.noticeSurface : colors.informationSurface }]}>
        <ControlIcon name={icon} color={success ? colors.positive : colors.informationText} />
      </View>
      <ScreenHeading title={title} description={description} />
    </>
  );
}

const local = StyleSheet.create({
  icon: { alignItems: 'center', borderRadius: radius.sm, height: 36, justifyContent: 'center', width: 36, marginTop: spacing.xs },
});
