export const introSlides = [
  {
    id: 'transactions',
    label: 'Transactions',
    title: 'See where your money goes.',
    description: 'Import a bank statement to browse your transactions, group spending and spot patterns.',
  },
  {
    id: 'budgets',
    label: 'Budgets',
    title: 'Give every rand a plan.',
    description: 'Set a monthly budget, track what you’ve spent and see what’s left before the month ends.',
  },
  {
    id: 'insights',
    label: 'Insights',
    title: 'Make sense of your month.',
    description: 'Compare money in and out, see which categories you spend most on and understand your cash flow.',
  },
] as const;

export type IntroSlideId = typeof introSlides[number]['id'];

export function introPageAtOffset(offset: number, width: number): number {
  if (!Number.isFinite(offset) || !Number.isFinite(width) || width <= 0) {
    return 0;
  }

  return Math.max(0, Math.min(introSlides.length - 1, Math.round(offset / width)));
}
