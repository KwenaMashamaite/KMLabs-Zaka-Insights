import { StyleSheet, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { AppColors } from '../../../../theme/appTheme';
import { radius, spacing } from '../../../../theme/layoutTokens';
import { ScreenHeading } from '../../../../shared/components/ScreenHeading';
import { LoginHeader } from './LoginHeader';

interface VerificationHeaderProps {
  colors: AppColors;
  title: string;
  description: string;
  onBack: () => void;
  busy: boolean;
}

export function VerificationHeader({ colors, title, description, onBack, busy }: VerificationHeaderProps) {
  return (
    <>
      <LoginHeader colors={colors} onBack={onBack} disabled={busy} />
      <View style={[local.icon, { backgroundColor: colors.informationSurface }]}>
        <ControlIcon name="mail" color={colors.informationText} />
      </View>
      <ScreenHeading title={title} description={description} />
    </>
  );
}

const local = StyleSheet.create({
  icon: { alignItems: 'center', borderRadius: radius.sm, height: 36, justifyContent: 'center', width: 36 },
});
