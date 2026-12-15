import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { allSalaryProviders } from '../../viewmodels/salaryPayslipList';

interface SalaryProviderSheetProps {
  label: string;
  onClose: () => void;
  onSelect: (provider: string) => void;
  providers: string[];
  selectedProvider: string;
}

export function SalaryProviderSheet({ label, onClose, onSelect, providers, selectedProvider }: SalaryProviderSheetProps) {
  const { colors } = useAppTheme();
  const [draft, setDraft] = useState(selectedProvider);
  return (
    <BottomSheet visible title={label} onClose={onClose}
      footer={<View style={styles.footer}>
        <ActionButton label="Cancel" variant="secondary" onPress={onClose} />
        <ActionButton label="Done" style={styles.copy} disabled={!providers.includes(draft)}
          onPress={() => { onSelect(draft); onClose(); }} />
      </View>}>
      <View style={styles.list}>
        {providers.map((provider) => {
          const selected = provider === draft;
          return (
            <Pressable key={provider} accessibilityRole="radio" accessibilityState={{ checked: selected }}
              onPress={() => setDraft(provider)} style={({ pressed }) => [styles.row, {
                borderColor: selected ? colors.border : colors.softBorder,
                backgroundColor: selected || pressed ? colors.surfaceRaised : colors.surface,
              }]}>
              <Text style={[typography.bodyLarge, styles.copy, { color: colors.text }]}>{provider === allSalaryProviders ? 'All providers' : provider}</Text>
              {selected ? <ControlIcon name="check" color={colors.text} /> : null}
            </Pressable>
          );
        })}
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  list: { gap: spacing.sm },
  row: { flexDirection: 'row', gap: spacing.sm, alignItems: 'center', minHeight: 48, padding: spacing.md, borderWidth: 1, borderRadius: radius.md },
  copy: { flex: 1 },
  footer: { flexDirection: 'row', gap: spacing.sm },
});
