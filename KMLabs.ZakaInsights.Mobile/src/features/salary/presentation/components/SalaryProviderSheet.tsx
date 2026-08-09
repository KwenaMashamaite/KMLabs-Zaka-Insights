import { Modal, Pressable, Text, View } from 'react-native';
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
    <Modal animationType="fade" onRequestClose={onClose} transparent visible={visible}>
      <Pressable style={styles.providerSheetBackdrop} onPress={onClose}>
        <Pressable style={styles.providerSheet} onPress={() => undefined}>
          <Text style={styles.providerSheetTitle}>{label}</Text>
          {providers.map((provider) => (
            <Pressable
              key={provider}
              onPress={() => {
                onSelect(provider);
                onClose();
              }}
              style={[styles.providerOption, provider === selectedProvider && styles.providerOptionActive]}
            >
              <Text style={styles.providerOptionText}>{provider === 'All' ? 'All providers' : provider}</Text>
              {provider === selectedProvider ? <Text style={styles.providerOptionCheck}>✓</Text> : null}
            </Pressable>
          ))}
        </Pressable>
      </Pressable>
    </Modal>
  );
}
