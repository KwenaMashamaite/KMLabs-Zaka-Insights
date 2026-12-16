import { useEffect, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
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
      {options.map((option) => {
        const active = option.id === activeOption;
        const unavailable = option.kind === 'unavailable';
        const content = (
          <>
            <View style={[
              styles.icon,
              { backgroundColor: active ? colors.tabSelectedSurface : colors.surfaceRaised },
            ]}>
              <MoreMenuIcon color={active ? colors.tabSelectedIcon : colors.muted} option={option.id} />
            </View>
            <View style={styles.copy}>
              <Text style={[styles.label, { color: unavailable ? colors.muted : colors.text }]}>{option.label}</Text>
              {option.kind === 'destination' && option.description ? (
                <Text style={[styles.hint, { color: colors.muted }]}>{option.description}</Text>
              ) : null}
              {active || unavailable ? (
                <Text style={[styles.hint, { color: colors.muted }]}>
                  {active ? 'Current destination' : 'Not available yet'}
                </Text>
              ) : null}
            </View>
            {!unavailable ? <Text accessibilityElementsHidden importantForAccessibility="no" style={[styles.arrow, { color: colors.muted }]}>›</Text> : null}
          </>
        );

        if (unavailable) {
          return (
            <View
              accessible
              accessibilityLabel={`${option.label}, not available yet`}
              key={option.id}
              style={[styles.row, { backgroundColor: colors.surface, borderColor: colors.softBorder }]}
            >
              {content}
            </View>
          );
        }

        return (
          <Pressable
            accessibilityRole="button"
            accessibilityState={{ selected: active }}
            key={option.id}
            onPress={() => select(option)}
            style={({ pressed }) => [
              styles.row,
              { backgroundColor: pressed ? colors.surfaceRaised : colors.surface, borderColor: active ? colors.border : colors.softBorder },
            ]}
          >
            {content}
          </Pressable>
        );
      })}
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  back: { alignSelf: 'flex-start', justifyContent: 'center', minHeight: 44, paddingRight: spacing.md },
  backLabel: { ...typography.body, fontWeight: '700' },
  row: {
    alignItems: 'center',
    borderRadius: radius.md,
    borderWidth: 1,
    flexDirection: 'row',
    gap: spacing.md,
    marginBottom: spacing.xs,
    minHeight: 56,
    paddingHorizontal: spacing.md,
    paddingVertical: spacing.sm,
  },
  icon: { alignItems: 'center', borderRadius: radius.sm, height: 36, justifyContent: 'center', width: 36 },
  copy: { flex: 1 },
  label: { ...typography.compactLabel },
  hint: typography.caption,
  arrow: { fontSize: 24 },
});
