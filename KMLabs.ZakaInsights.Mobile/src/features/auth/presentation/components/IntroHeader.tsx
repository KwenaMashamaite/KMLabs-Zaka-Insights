import { StyleSheet, View } from 'react-native';
import { BrandLockup } from '../../../../shared/components/BrandLockup';
import { spacing } from '../../../../theme/layoutTokens';

export function IntroHeader() {
  return (
    <View style={styles.header}>
      <BrandLockup markSize={32} isHeading={false} />
    </View>
  );
}

const styles = StyleSheet.create({
  header: { minHeight: 48, flexDirection: 'row', alignItems: 'center', paddingHorizontal: spacing.screen },
});
