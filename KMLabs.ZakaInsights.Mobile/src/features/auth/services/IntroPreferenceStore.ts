import { File, Paths } from 'expo-file-system';
import { IntroPreferenceError } from './introPreference';

function introPreferenceFile(): File {
  return new File(Paths.document, 'zaka-insights-intro-seen');
}

/** Stores the walkthrough preference in the app installation's document directory. */
export class IntroPreferenceStore {
  public async hasSeen(): Promise<boolean> {
    try {
      const file = introPreferenceFile();
      return file.exists && (await file.text()) === 'seen';
    } catch {
      throw new IntroPreferenceError();
    }
  }

  public async markSeen(): Promise<void> {
    try {
      const file = introPreferenceFile();
      file.create({ overwrite: true });
      file.write('seen');
    } catch {
      throw new IntroPreferenceError();
    }
  }
}

export const introPreferenceStore = new IntroPreferenceStore();
