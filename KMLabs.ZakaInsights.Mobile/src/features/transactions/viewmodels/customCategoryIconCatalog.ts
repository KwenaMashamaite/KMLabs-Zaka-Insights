import type { BudgetIconOption } from '../../budgets/models/BudgetIconOption';
import { budgetIconOptions, findBudgetIcon } from '../../budgets/viewmodels/budgetIconCatalog';

export interface CustomCategoryIconOption extends BudgetIconOption {
  sprite?: { column: number; row: number };
}

export const customCategoryAtlasColumns = 4;

const atlas = require('../../../../assets/category-icons/granular.webp');

// Row-major coordinates in the transparent atlas. The keys are persisted identifiers.
const granular = [
  ['alcohol', 'Alcohol', 'Drinks and cannabis', 'wine spirits liquor drinks'],
  ['cannabis', 'Cannabis', 'Drinks and cannabis', 'hemp dispensary cbd'],
  ['beer', 'Beer', 'Drinks and cannabis', 'lager brewery ale draught craft'],
  ['cocktails', 'Cocktails', 'Drinks and cannabis', 'mixed drinks martini mocktails'],
  ['cinema', 'Cinema', 'Entertainment', 'movies movie theatre popcorn film'],
  ['concerts', 'Concerts', 'Entertainment', 'live performance gigs stage tickets'],
  ['video-streaming', 'Video streaming', 'Entertainment', 'tv movies series netflix showmax'],
  ['music', 'Music', 'Entertainment', 'headphones audio streaming spotify records'],
  ['airtime', 'Airtime', 'Phone and internet', 'mobile data sim prepaid vodacom mtn telkom cell c'],
  ['car-wash', 'Car wash', 'Car and transport', 'auto detailing valet exterior cleaning'],
  ['car-insurance', 'Car insurance', 'Car and transport', 'motor vehicle cover premium'],
  ['broadband', 'Broadband', 'Phone and internet', 'fibre wifi wi-fi fixed internet router'],
  ['bus-fare', 'Bus fare', 'Car and transport', 'bus transit ticket fare commute'],
  ['ev-charging', 'EV charging', 'Car and transport', 'electric car vehicle charger battery'],
  ['tea', 'Tea', 'Food and household', 'chai rooibos tea shop hot drinks'],
  ['prescriptions', 'Prescriptions', 'Health and protection', 'medicine medicines medication pharmacy chronic prescription'],
] as const;

const granularIcons: CustomCategoryIconOption[] = granular.map(([key, label, group, keywords], index) => ({
  key: 'custom-' + key, label, group, keywords, source: atlas,
  sprite: { column: index % customCategoryAtlasColumns, row: Math.floor(index / customCategoryAtlasColumns) },
}));

const generalIcons: CustomCategoryIconOption[] = budgetIconOptions.map((option) => {
  if (['phone', 'internet'].includes(option.key)) return { ...option, group: 'Phone and internet' };
  if (option.group === 'Transport') return { ...option, group: 'Car and transport' };
  if (['entertainment', 'events', 'gaming', 'streaming', 'sports'].includes(option.key)) return { ...option, group: 'Entertainment' };
  return option;
});

export const customCategoryIcons: readonly CustomCategoryIconOption[] = [...granularIcons, ...generalIcons];

const iconsByKey = new Map(customCategoryIcons.map((option) => [option.key, option]));
function normalize(value: string): string {
  return value.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^a-z0-9]+/g, ' ').trim();
}

export function findCustomCategoryIcon(key?: string | null): CustomCategoryIconOption | undefined {
  return iconsByKey.get(key?.trim().toLowerCase() ?? '') ?? findBudgetIcon(key);
}

export function searchCustomCategoryIcons(query: string): readonly CustomCategoryIconOption[] {
  const terms = normalize(query).split(' ').filter(Boolean);
  return terms.length ? customCategoryIcons.filter((option) => {
    const text = normalize([option.label, option.group, option.keywords, option.key].join(' '));
    return terms.every((term) => text.includes(term));
  }) : customCategoryIcons;
}
