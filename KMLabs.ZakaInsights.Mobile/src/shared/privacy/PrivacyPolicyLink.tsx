import { MenuRow } from 'kmlabs.components.reactnative';
import { useState } from 'react';
import { Keyboard, Linking, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { spacing, typography } from '../../theme/layoutTokens';
import { BottomSheet } from '../components/BottomSheet';
import policy from './privacyPolicy.json';

export function PrivacyPolicyLink({ registration = false }: { registration?: boolean }) {
  const { colors } = useAppTheme();
  const [visible, setVisible] = useState(false);
  const [emailError, setEmailError] = useState(false);

  function open() {
    Keyboard.dismiss();
    setEmailError(false);
    setVisible(true);
  }

  async function emailSupport() {
    try {
      await Linking.openURL(`mailto:${policy.supportEmail}`);
    } catch {
      setEmailError(true);
    }
  }

  return (
    <>
      {registration ? (
        <Text style={[typography.body, { color: colors.muted }]}>
          {`${policy.registrationDisclosure} `}
          <Text accessibilityRole="link" onPress={open} style={[styles.link, { color: colors.informationText }]}>
            {policy.title}
          </Text>
          {'.'}
        </Text>
      ) : (
        <MenuRow icon="lock" label={policy.title} onPress={open} />
      )}
      <BottomSheet
        visible={visible}
        title={policy.title}
        subtitle={`Last updated ${policy.lastUpdatedLabel}`}
        onClose={() => setVisible(false)}
      >
        <View style={styles.policy}>
          {policy.sections.map(({ title, body }) => (
            <View key={title} style={styles.section}>
              <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
              <Text style={[typography.body, { color: colors.text }]}>{body}</Text>
            </View>
          ))}
          <Text
            accessibilityRole="link"
            onPress={() => { void emailSupport(); }}
            style={[typography.body, styles.link, { color: colors.informationText }]}
          >
            {policy.supportEmail}
          </Text>
          {emailError ? (
            <Text accessibilityLiveRegion="polite" style={[typography.body, { color: colors.muted }]}>
              Could not open an email app. You can enter the address manually.
            </Text>
          ) : null}
        </View>
      </BottomSheet>
    </>
  );
}

const styles = StyleSheet.create({
  policy: { gap: spacing.lg },
  section: { gap: spacing.xs },
  link: { textDecorationLine: 'underline', fontWeight: '600' },
});
