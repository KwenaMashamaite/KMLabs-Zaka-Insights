import { Modal, Pressable, StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { AppColors } from '../../../../theme/appTheme';
import { MoreMenuOption, MoreMenuOptionId } from '../../models/MoreMenuOption';
import { MoreMenuIcon } from './MoreMenuIcon';

interface MoreMenuProps {
  activeOption?: MoreMenuOptionId;
  onClose: () => void;
  onSelect: (option: MoreMenuOptionId) => void;
  options: MoreMenuOption[];
  visible: boolean;
}

export function MoreMenu({ activeOption, onClose, onSelect, options, visible }: MoreMenuProps) {
  const { colors } = useAppTheme();
  const insets = useSafeAreaInsets();
  const styles = createStyles(colors, insets.bottom);

  return (
    <Modal
      animationType="fade"
      onRequestClose={onClose}
      statusBarTranslucent
      transparent
      visible={visible}
    >
      <Pressable accessibilityLabel="Close More menu" style={styles.backdrop} onPress={onClose}>
        <Pressable style={styles.panel} onPress={() => undefined}>
          {options.map((option) => (
            <Pressable
              accessibilityRole="menuitem"
              key={option.id}
              onPress={() => onSelect(option.id)}
              style={({ pressed }) => [
                styles.option,
                option.id === activeOption && styles.optionActive,
                pressed && styles.optionPressed,
              ]}
            >
              <MoreMenuIcon color={option.id === 'signout' ? colors.error : colors.text} option={option.id} />
              <Text style={[styles.optionLabel, option.id === 'signout' && styles.optionDestructive]}>{option.label}</Text>
            </Pressable>
          ))}
        </Pressable>
      </Pressable>
    </Modal>
  );
}

function createStyles(colors: AppColors, bottomInset: number) {
  return StyleSheet.create({
    backdrop: {
      backgroundColor: 'transparent',
      flex: 1,
      justifyContent: 'flex-end',
    },
    option: {
      alignItems: 'center',
      borderRadius: 7,
      flexDirection: 'row',
      gap: 12,
      minHeight: 48,
      paddingHorizontal: 14,
    },
    optionLabel: {
      color: colors.text,
      fontSize: 14,
      fontWeight: '800',
    },
    optionDestructive: {
      color: colors.error,
    },
    optionPressed: {
      backgroundColor: colors.surfaceRaised,
    },
    optionActive: {
      backgroundColor: colors.surfaceRaised,
      borderLeftColor: colors.text,
      borderLeftWidth: 3,
    },
    panel: {
      backgroundColor: colors.surface,
      borderColor: colors.border,
      borderRadius: 10,
      borderWidth: 2,
      bottom: bottomInset + 66,
      elevation: 12,
      padding: 6,
      position: 'absolute',
      right: 12,
      shadowColor: '#000000',
      shadowOffset: { height: 8, width: 0 },
      shadowOpacity: 0.2,
      shadowRadius: 12,
      width: 210,
    },
  });
}
