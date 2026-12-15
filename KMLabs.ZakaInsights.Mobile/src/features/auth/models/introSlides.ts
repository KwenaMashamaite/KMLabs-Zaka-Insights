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

/** Fictional preview content, used only by the first-launch illustrations. */
export const introExamples = {
  transactions: {
    title: 'Bank statement',
    caption: 'Imported transactions',
    category: 'Groceries',
    amount: '−R 842.60',
  },
  budgets: {
    title: 'December budget',
    remaining: 'R 4,850 left',
    category: 'Groceries',
    spent: 'R 2,408 spent',
  },
  insights: {
    title: 'December cash flow',
    income: 'Money in',
    expense: 'Money out',
    caption: 'Illustrative monthly overview',
    bars: [
      { income: '62%', expense: '40%' },
      { income: '45%', expense: '28%' },
      { income: '88%', expense: '63%' },
      { income: '70%', expense: '49%' },
    ],
  },
} as const;

export function getIntroPageControls(page: number) {
  const last = introSlides.length - 1;
  return {
    previous: page > 0 ? page - 1 : null,
    next: page < last ? page + 1 : null,
    showGetStarted: page === last,
  };
}
