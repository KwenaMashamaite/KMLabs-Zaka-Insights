import { useEffect, useState } from 'react';
import { Pressable, StyleSheet, Text } from 'react-native';
import { DestinationRow } from 'kmlabs.components.reactnative';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { MoreDestinationId, MoreMenuAction, MoreMenuOption } from '../../models/MoreMenuOption';
import { morePreferencesOptions, moreWorkspaceOptions } from '../../models/moreMenuOptions';
import { MoreMenuIcon } from './MoreMenuIcon';

interface MoreMenuProps {
  activeOption?: MoreDestinationId;
  onClose: () => void;
  onSelect: (option: MoreMenuAction) => void;
  visible: boolean;
}

export function MoreMenu({ activeOption, onClose, onSelect, visible }: MoreMenuProps) {
  const { colors } = useAppTheme();
  const [showPreferences, setShowPreferences] = useState(false);

  useEffect(() => {
    if (!visible) {
      setShowPreferences(false);
    }
  }, [visible]);

  const close = () => {
    setShowPreferences(false);
    onClose();
  };

  const select = (option: MoreMenuOption) => {
    if (option.kind === 'group') {
      setShowPreferences(true);
    } else if (option.kind === 'destination' || option.kind === 'action') {
      setShowPreferences(false);
      onSelect(option.id);
    }
  };

  const options = showPreferences ? morePreferencesOptions : moreWorkspaceOptions;

  return (
    <BottomSheet
      onClose={close}
      subtitle={showPreferences ? 'Account and app options.' : 'Choose a workspace.'}
      title={showPreferences ? 'Preferences & app' : 'More'}
      visible={visible}
    >
      {showPreferences ? (
        <Pressable accessibilityRole="button" onPress={() => setShowPreferences(false)} style={styles.back}>
          <Text style={[styles.backLabel, { color: colors.muted }]}>‹ More</Text>
        </Pressable>
      ) : null}
      {options.map((option) => <DestinationRow key={option.id} compact label={option.label}
        labelVariant={option.kind === 'action' ? 'default' : 'navigation'}
        description={option.description}
        selected={option.id === activeOption} unavailable={option.kind === 'unavailable'}
        selectedInk={colors.tabSelectedIcon} selectedSurface={colors.tabSelectedSurface}
        renderIcon={() => <MoreMenuIcon option={option.id} />}
        onPress={() => select(option)} />)}

    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  back: { alignSelf: 'flex-start', justifyContent: 'center', minHeight: 44, paddingRight: spacing.md },
  backLabel: { ...typography.body, fontWeight: '700' },
});
