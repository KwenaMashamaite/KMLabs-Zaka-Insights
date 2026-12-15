import type { AuthStartupRoute } from '../models/AuthStartupRoute';
import type { IntroDestination } from '../models/AuthNavigation';

export type IntroExit = 'continue' | 'sign-in';

export class IntroPreferenceError extends Error {
  public constructor() {
    super('The walkthrough preference could not be saved or read.');
    this.name = 'IntroPreferenceError';
  }
}

/** Selects the intro only for a signed-out launch that has not seen it. */
export async function resolveIntroRoute(
  destination: IntroDestination,
  biometricEnabled: boolean,
  hasSeen: () => Promise<boolean>,
): Promise<AuthStartupRoute> {
  if (biometricEnabled || await hasSeen()) {
    return destination === 'Login' ? { name: 'Login' } : { name: 'Welcome' };
  }

  return { name: 'Intro', params: { destination } };
}

/** Persists the preference before leaving the walkthrough. */
export async function completeIntro(
  markSeen: () => Promise<void>,
  destination: IntroDestination,
  exit: IntroExit,
): Promise<IntroDestination> {
  await markSeen();
  return exit === 'sign-in' ? 'Login' : destination;
}
