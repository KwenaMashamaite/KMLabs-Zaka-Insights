import { AuthLink } from 'kmlabs.components.reactnative';
import { TextLink } from '../../../../shared/components/TextLink';

export function AuthLinkPrompt({ prompt, label, disabled, onPress }: {
  prompt: string;
  label: string;
  disabled?: boolean;
  onPress: () => void;
}) {
  return <AuthLink prompt={prompt} action={label} onPress={onPress}
    renderAction={(action, press) => <TextLink label={action} disabled={disabled} onPress={press} />} />;
}
