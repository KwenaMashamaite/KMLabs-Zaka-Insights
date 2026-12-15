import { Pressable, Text } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SalaryStyles } from '../salaryStyles';

interface SalaryProviderSheetProps {
  label: string;
  onClose: () => void;
  onSelect: (provider: string) => void;
  providers: string[];
  selectedProvider: string;
  styles: SalaryStyles;
  visible: boolean;
}

export function SalaryProviderSheet({ label, onClose, onSelect, providers, selectedProvider, styles, visible }: SalaryProviderSheetProps) {
  return (
    <BottomSheet visible={visible} title={label} onClose={onClose}>
      {providers.map((provider) => (
        <Pressable key={provider} accessibilityRole="radio" accessibilityState={{ checked: provider === selectedProvider }}
          onPress={() => { onSelect(provider); onClose(); }}
          style={[styles.providerOption, provider === selectedProvider && styles.providerOptionActive]}>
          <Text style={styles.providerOptionText}>{provider === 'All' ? 'All providers' : provider}</Text>
          {provider === selectedProvider ? <Text style={styles.providerOptionCheck}>✓</Text> : null}
        </Pressable>
      ))}
    </BottomSheet>
  );
}