import type { ThemeMode } from '../../../theme/ThemeMode';
import type { HomeBalanceGroup } from '../models/homeFinancialData';

const themes = {
  dark: {
    transactional: { surface: '#1A2421', border: '#35453F', foreground: '#A4C8B7' },
    credit: { surface: '#271F22', border: '#48373E', foreground: '#D6A7AF' },
    savings: { surface: '#28241D', border: '#4A3F2E', foreground: '#D6BC91' },
  },
  light: {
    transactional: { surface: '#EDF3F0', border: '#D2DFD7', foreground: '#37614F' },
    credit: { surface: '#F5EEEE', border: '#E4D4D8', foreground: '#804A55' },
    savings: { surface: '#F6F1E8', border: '#E5D9C5', foreground: '#735628' },
  },
} as const;

/** Subdued category tints, separate from alert surfaces and warning semantics. */
export function homeBalanceTone(theme: ThemeMode, kind: HomeBalanceGroup['kind']) {
  return themes[theme][kind];
}
