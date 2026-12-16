import { ActionButton } from '../../../../shared/components/ActionButton';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';

export function AccountDeletedView({ cleanupComplete, onContinue }: { cleanupComplete: boolean; onContinue: () => void }) {
  return <Screen backdrop="home" header={<ScreenHeader title="Account deleted" description="Continue to the welcome screen." />}
    footer={<ActionButton label="Continue" onPress={onContinue} />}>
    <FeedbackNotice title="Account removed" message="Your ZakaInsights account was deleted." tone="success" />
    {!cleanupComplete ? <FeedbackNotice title="Some sign-in data may remain on this device"
      message="If the app still shows an old biometric prompt, clear its local data in your device settings." tone="warning" /> : null}
  </Screen>;
}
