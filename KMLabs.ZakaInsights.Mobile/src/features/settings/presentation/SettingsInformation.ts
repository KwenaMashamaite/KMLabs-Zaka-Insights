import type { InformationDocument } from 'kmlabs.components.reactnative';
import { informationNote, paragraphSection } from './SettingsHelpFormats';

export function settingHelp(title: string, introduction: string, notes: readonly string[] = []): InformationDocument {
  return {
    title: 'About ' + title.replace(/^[A-Z](?=[a-z])/, (letter) => letter.toLowerCase()), introduction,
    blocks: notes.length ? [{ type: 'section', title: 'What to know', bullets: notes }] : undefined,
  };
}

export const settingsHelp = {
  appearance: {
    title: 'About theme', introduction: 'Choose how ZakaInsights looks on this device.',
    blocks: [
      paragraphSection('System', 'Follow your device’s appearance and update when it changes.'),
      paragraphSection('Light', 'Keep the app light even when your device switches to dark mode.'),
      paragraphSection('Dark', 'Keep the app dark even when your device switches to light mode.'),
    ],
  },
  timeout: {
    title: 'About inactivity timeout', introduction: 'Choose how long this phone can sit idle before you’re signed out.',
    blocks: [
      paragraphSection('Choose a duration', 'Pick 30 seconds or 1, 2, 5, 7 or 10 minutes. The default is 2 minutes.'),
      informationNote('This phone only', 'The timeout measures inactivity, not how long you’ve used the app. Activity keeps your session open when it can be renewed.'),
    ],
  },
  security: {
    title: 'About the document password', introduction: 'A separate password protects access to your financial documents.',
    blocks: [
      paragraphSection('Set or reset', 'Use the document password controls to set it. If you forget it, request a one-time code by email to reset it.'),
      informationNote('Your sign-in', 'This does not change your app sign-in password.'),
    ],
  },
  access: {
    title: 'About personal access tokens', introduction: 'Give an integration access to the budgets you authorise.',
    blocks: [
      { type: 'section', title: 'Manage access', bullets: [
        'Grant only the permissions the integration needs.',
        'Copy a new secret when it appears. It cannot be viewed again later.',
      ] },
      informationNote('Replacing a token', 'Revoking or replacing a token stops the old one from working.'),
    ],
  },
  tokenExpiry: {
    title: 'About token expiration', introduction: 'Choose when the integration will stop being able to use the new token.',
    blocks: [
      paragraphSection('30 days, 90 days or 1 year', 'The token stops working after the selected time. Choose the shortest period that suits the integration.'),
      paragraphSection('Never', 'The token has no expiry date and can be used until you revoke or delete it.'),
    ],
  },
  tokenPermissions: {
    title: 'About budget permissions', introduction: 'Choose which budget actions the integration may perform.',
    blocks: [
      paragraphSection('Read', 'View the budget information you select, such as periods, items or matched transactions.'),
      paragraphSection('Write', 'Perform only the selected changes, such as creating or finalising budget periods, or editing budget items.'),
      informationNote('Limit access', 'Only select actions the integration needs. These permissions apply to this token.'),
    ],
  },
  permissions: {
    title: 'About Chat tool permissions', introduction: 'Control which areas and actions Financial Chat can use.',
    blocks: [
      { type: 'section', title: 'Access levels', bullets: [
        'Read lets the assistant view allowed information so it can answer questions.',
        'Write lets the assistant perform allowed changes when you ask.',
      ] },
      paragraphSection('Permission hierarchy', 'Turning Read or Write off blocks the operations below it. You can restrict individual operations under an enabled parent.'),
      informationNote('Account rules', 'These settings do not grant access your account does not already have or bypass approvals.'),
    ],
  },
} satisfies Record<string, InformationDocument>;
