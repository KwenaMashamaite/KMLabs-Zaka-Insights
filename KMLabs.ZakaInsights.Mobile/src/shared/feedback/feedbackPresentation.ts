import type { FeedbackTone } from '../../theme/appTheme';
import type { ControlIconName } from '../components/ControlIcon';

interface FeedbackPresentation {
  icon: ControlIconName;
  role?: 'alert';
  liveRegion: 'polite';
}

export const feedbackPresentation: Record<FeedbackTone, FeedbackPresentation> = {
  info: { icon: 'info', liveRegion: 'polite' },
  warning: { icon: 'alert', liveRegion: 'polite' },
  error: { icon: 'error-circle', role: 'alert', liveRegion: 'polite' },
  success: { icon: 'check', liveRegion: 'polite' },
};
