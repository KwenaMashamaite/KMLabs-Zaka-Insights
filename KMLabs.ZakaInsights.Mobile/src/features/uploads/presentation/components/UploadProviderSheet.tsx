import { Pressable, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { UploadProviderOption } from '../../models/UploadApiTypes';
import { UploadStyles } from '../uploadStyles';

interface UploadProviderSheetProps {
  visible: boolean;
  selectedProviderId: string;
  providers: UploadProviderOption[];
  label: string;
  onClose: () => void;
  onSelect: (providerId: string) => void;
  styles: UploadStyles;
}

export function UploadProviderSheet({ visible, selectedProviderId, providers, label, onClose, onSelect, styles }: UploadProviderSheetProps) {
  return (
    <BottomSheet visible={visible} title="Choose a provider" eyebrow={label} onClose={onClose}
      footer={<ActionButton label="Cancel" variant="secondary" onPress={onClose} />}>
      {providers.map((provider, index) => {
        const selected = provider.id === selectedProviderId;
        return (
          <Pressable key={provider.id} accessibilityRole="radio" accessibilityState={{ checked: selected }}
            onPress={() => { onSelect(provider.id); onClose(); }}
            style={[styles.providerOption, selected && styles.providerOptionSelected, index === providers.length - 1 && styles.providerOptionLast]}>
            <Text style={styles.providerOptionText}>{provider.name}</Text>
            {selected ? <View style={styles.providerOptionCheck}><Text style={styles.providerOptionCheckText}>✓</Text></View> : null}
          </Pressable>
        );
      })}
    </BottomSheet>
  );
}