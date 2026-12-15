export type DescriptionMatchType = 1 | 2 | 3;

export const descriptionMatchTypes: Array<{ value: DescriptionMatchType; label: string }> = [
  { value: 1, label: 'Equals' },
  { value: 2, label: 'Contains' },
  { value: 3, label: 'Does not contain' },
];
