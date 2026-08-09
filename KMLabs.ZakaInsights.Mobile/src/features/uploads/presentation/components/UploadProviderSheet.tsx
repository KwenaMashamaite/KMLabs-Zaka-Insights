import { Modal, Pressable, Text, View } from 'react-native';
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
  return <Modal animationType="slide" onRequestClose={onClose} transparent visible={visible}><Pressable onPress={onClose} style={styles.modalBackdrop}><Pressable onPress={(event) => event.stopPropagation()} style={styles.providerSheet}><View style={styles.sheetHandle} /><Text style={styles.sheetEyebrow}>{label}</Text><Text style={styles.sheetTitle}>Choose a provider</Text><View style={styles.providerOptions}>{providers.map((provider, index) => { const selected = provider.id === selectedProviderId; return <Pressable key={provider.id} onPress={() => { onSelect(provider.id); onClose(); }} style={[styles.providerOption, selected && styles.providerOptionSelected, index === providers.length - 1 && styles.providerOptionLast]}><Text style={styles.providerOptionText}>{provider.name}</Text>{selected ? <View style={styles.providerOptionCheck}><Text style={styles.providerOptionCheckText}>✓</Text></View> : null}</Pressable>; })}</View><Pressable onPress={onClose} style={styles.sheetCancel}><Text style={styles.sheetCancelText}>Cancel</Text></Pressable></Pressable></Pressable></Modal>;
}
