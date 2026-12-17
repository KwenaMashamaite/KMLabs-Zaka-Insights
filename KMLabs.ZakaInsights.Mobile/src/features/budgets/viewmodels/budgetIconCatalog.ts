import type { BudgetIconOption } from '../models/BudgetIconOption';

export const defaultBudgetIconKey = 'budget';

// Static require calls keep every illustration available offline in the native bundle.
export const budgetIconOptions: readonly BudgetIconOption[] = [
  { key: 'home', label: 'Home', group: 'Home and bills', keywords: 'housing property accommodation', source: require('../../../../assets/budget-icons/home.webp') },
  { key: 'budget', label: 'Budget', group: 'Money', keywords: 'planning expenses allowance general miscellaneous other', source: require('../../../../assets/budget-icons/budget.webp') },
  { key: 'groceries', label: 'Groceries', group: 'Food and household', keywords: 'food supermarket fresh produce essentials grocery', source: require('../../../../assets/budget-icons/groceries.webp') },
  { key: 'transportation', label: 'Transportation', group: 'Transport', keywords: 'transport commute transit vehicle', source: require('../../../../assets/budget-icons/transportation.webp') },
  { key: 'entertainment', label: 'Entertainment', group: 'Lifestyle', keywords: 'cinema movies theatre culture leisure', source: require('../../../../assets/budget-icons/entertainment.webp') },
  { key: 'healthcare', label: 'Healthcare', group: 'Health and protection', keywords: 'health doctor clinic hospital healthcare checkup', source: require('../../../../assets/budget-icons/healthcare.webp') },
  { key: 'savings', label: 'Savings', group: 'Money', keywords: 'saving goal piggy bank reserve', source: require('../../../../assets/budget-icons/savings.webp') },
  { key: 'phone', label: 'Phone', group: 'Home and bills', keywords: 'mobile cellphone airtime data cellular contract', source: require('../../../../assets/budget-icons/phone.webp') },
  { key: 'family', label: 'Family', group: 'People and giving', keywords: 'relatives dependants household support parents allowance', source: require('../../../../assets/budget-icons/family.webp') },
  { key: 'shopping', label: 'Shopping', group: 'Lifestyle', keywords: 'retail purchases mall online', source: require('../../../../assets/budget-icons/shopping.webp') },
  { key: 'rent', label: 'Rent', group: 'Home and bills', keywords: 'rental landlord lease housing apartment', source: require('../../../../assets/budget-icons/rent.webp') },
  { key: 'mortgage', label: 'Mortgage', group: 'Home and bills', keywords: 'bond home loan house repayment', source: require('../../../../assets/budget-icons/mortgage.webp') },
  { key: 'electricity', label: 'Electricity', group: 'Home and bills', keywords: 'prepaid power eskom load shedding lights energy utilities', source: require('../../../../assets/budget-icons/electricity.webp') },
  { key: 'water', label: 'Water', group: 'Home and bills', keywords: 'utilities rates sanitation sewer municipal bill', source: require('../../../../assets/budget-icons/water.webp') },
  { key: 'internet', label: 'Internet', group: 'Home and bills', keywords: 'fibre fiber wifi broadband network isp', source: require('../../../../assets/budget-icons/internet.webp') },
  { key: 'home-maintenance', label: 'Home maintenance', group: 'Home and bills', keywords: 'repairs diy plumbing electrician garden renovation', source: require('../../../../assets/budget-icons/home-maintenance.webp') },
  { key: 'dining', label: 'Dining', group: 'Food and household', keywords: 'restaurants eating out food meals', source: require('../../../../assets/budget-icons/dining.webp') },
  { key: 'takeaways', label: 'Takeaways', group: 'Food and household', keywords: 'takeout food delivery fast food', source: require('../../../../assets/budget-icons/takeaways.webp') },
  { key: 'coffee', label: 'Coffee', group: 'Food and household', keywords: 'tea cafe caffeine drinks', source: require('../../../../assets/budget-icons/coffee.webp') },
  { key: 'household', label: 'Household supplies', group: 'Food and household', keywords: 'cleaning kitchen toiletries essentials', source: require('../../../../assets/budget-icons/household.webp') },
  { key: 'clothing', label: 'Clothing', group: 'Lifestyle', keywords: 'clothes shoes fashion clothing wardrobe', source: require('../../../../assets/budget-icons/clothing.webp') },
  { key: 'personal-care', label: 'Personal care', group: 'Lifestyle', keywords: 'hair barber skincare cosmetics salon grooming', source: require('../../../../assets/budget-icons/personal-care.webp') },
  { key: 'fitness', label: 'Fitness', group: 'Lifestyle', keywords: 'gym workout training exercise', source: require('../../../../assets/budget-icons/fitness.webp') },
  { key: 'sports', label: 'Sports', group: 'Lifestyle', keywords: 'sportswear sporting equipment rugby soccer football', source: require('../../../../assets/budget-icons/sports.webp') },
  { key: 'streaming', label: 'Streaming', group: 'Lifestyle', keywords: 'tv music video netflix showmax spotify dstv', source: require('../../../../assets/budget-icons/streaming.webp') },
  { key: 'gaming', label: 'Gaming', group: 'Lifestyle', keywords: 'games console computer xbox playstation', source: require('../../../../assets/budget-icons/gaming.webp') },
  { key: 'subscriptions', label: 'Subscriptions', group: 'Lifestyle', keywords: 'membership recurring apps services software licences', source: require('../../../../assets/budget-icons/subscriptions.webp') },
  { key: 'books', label: 'Books', group: 'Lifestyle', keywords: 'reading ebooks library magazines', source: require('../../../../assets/budget-icons/books.webp') },
  { key: 'education', label: 'Education', group: 'People and giving', keywords: 'school tuition fees college university courses', source: require('../../../../assets/budget-icons/education.webp') },
  { key: 'childcare', label: 'Childcare', group: 'People and giving', keywords: 'crèche creche daycare nanny nursery children kids', source: require('../../../../assets/budget-icons/childcare.webp') },
  { key: 'pets', label: 'Pets', group: 'People and giving', keywords: 'pet food vet dog cat animals', source: require('../../../../assets/budget-icons/pets.webp') },
  { key: 'donations', label: 'Donations', group: 'People and giving', keywords: 'charity giving church tithes zakat', source: require('../../../../assets/budget-icons/donations.webp') },
  { key: 'fuel', label: 'Fuel', group: 'Transport', keywords: 'petrol diesel gas petrol station filling', source: require('../../../../assets/budget-icons/fuel.webp') },
  { key: 'car-payment', label: 'Car payment', group: 'Transport', keywords: 'vehicle finance installment instalment repayment auto loan', source: require('../../../../assets/budget-icons/car-payment.webp') },
  { key: 'car-maintenance', label: 'Car maintenance', group: 'Transport', keywords: 'service tyres tires repairs mechanic parts', source: require('../../../../assets/budget-icons/car-maintenance.webp') },
  { key: 'parking', label: 'Parking', group: 'Transport', keywords: 'garage parking meter permit', source: require('../../../../assets/budget-icons/parking.webp') },
  { key: 'tolls', label: 'Tolls', group: 'Transport', keywords: 'toll gate e-toll toll road tolls road trip', source: require('../../../../assets/budget-icons/tolls.webp') },
  { key: 'public-transport', label: 'Public transport', group: 'Transport', keywords: 'bus train taxi minibus gautrain commuting', source: require('../../../../assets/budget-icons/public-transport.webp') },
  { key: 'ride-hailing', label: 'Ride-hailing', group: 'Transport', keywords: 'uber bolt cab taxi ride share rideshare', source: require('../../../../assets/budget-icons/ride-hailing.webp') },
  { key: 'travel', label: 'Travel', group: 'Travel and occasions', keywords: 'flights airplane plane air fare airfare trip passport', source: require('../../../../assets/budget-icons/travel.webp') },
  { key: 'accommodation', label: 'Accommodation', group: 'Travel and occasions', keywords: 'hotel lodging rental guesthouse airbnb bookings', source: require('../../../../assets/budget-icons/accommodation.webp') },
  { key: 'insurance', label: 'Insurance', group: 'Health and protection', keywords: 'cover premiums car home life household policy', source: require('../../../../assets/budget-icons/insurance.webp') },
  { key: 'medical-aid', label: 'Medical aid', group: 'Health and protection', keywords: 'medical scheme health insurance hospital plan', source: require('../../../../assets/budget-icons/medical-aid.webp') },
  { key: 'pharmacy', label: 'Pharmacy', group: 'Health and protection', keywords: 'medication medicine prescriptions chemist', source: require('../../../../assets/budget-icons/pharmacy.webp') },
  { key: 'dental', label: 'Dental', group: 'Health and protection', keywords: 'dentist teeth orthodontics braces', source: require('../../../../assets/budget-icons/dental.webp') },
  { key: 'emergency-fund', label: 'Emergency fund', group: 'Money', keywords: 'emergency buffer reserve contingency savings', source: require('../../../../assets/budget-icons/emergency-fund.webp') },
  { key: 'investments', label: 'Investments', group: 'Money', keywords: 'invest shares stocks ETF funds brokerage interest', source: require('../../../../assets/budget-icons/investments.webp') },
  { key: 'retirement', label: 'Retirement', group: 'Money', keywords: 'pension provident annuity retirement savings', source: require('../../../../assets/budget-icons/retirement.webp') },
  { key: 'income', label: 'Income', group: 'Money', keywords: 'salary wages earnings pay freelance payslip', source: require('../../../../assets/budget-icons/income.webp') },
  { key: 'bonus', label: 'Bonus', group: 'Money', keywords: 'commission overtime incentive extra income', source: require('../../../../assets/budget-icons/bonus.webp') },
  { key: 'taxes', label: 'Taxes', group: 'Money', keywords: 'tax SARS PAYE income tax returns', source: require('../../../../assets/budget-icons/taxes.webp') },
  { key: 'bank-fees', label: 'Bank fees', group: 'Money', keywords: 'banking charges account fees service fees', source: require('../../../../assets/budget-icons/bank-fees.webp') },
  { key: 'credit-card', label: 'Credit card', group: 'Money', keywords: 'credit card balance payments revolving', source: require('../../../../assets/budget-icons/credit-card.webp') },
  { key: 'loan', label: 'Loan', group: 'Money', keywords: 'borrowed lending repayment personal loan instalment', source: require('../../../../assets/budget-icons/loan.webp') },
  { key: 'debt-repayment', label: 'Debt repayment', group: 'Money', keywords: 'debt loans payback settlement obligations', source: require('../../../../assets/budget-icons/debt-repayment.webp') },
  { key: 'school-uniform', label: 'School uniform', group: 'People and giving', keywords: 'school clothes blazer shoes learners kids', source: require('../../../../assets/budget-icons/school-uniform.webp') },
  { key: 'gifts', label: 'Gifts', group: 'People and giving', keywords: 'presents birthdays gifting', source: require('../../../../assets/budget-icons/gifts.webp') },
  { key: 'holidays', label: 'Holidays', group: 'Travel and occasions', keywords: 'vacation getaway festive leave sightseeing', source: require('../../../../assets/budget-icons/holidays.webp') },
  { key: 'events', label: 'Events', group: 'Travel and occasions', keywords: 'tickets concert party gathering wedding', source: require('../../../../assets/budget-icons/events.webp') },
  { key: 'laundry', label: 'Laundry', group: 'Food and household', keywords: 'dry cleaning laundromat washing ironing', source: require('../../../../assets/budget-icons/laundry.webp') },
  { key: 'security', label: 'Security', group: 'Home and bills', keywords: 'alarm monitoring armed response lock home protection', source: require('../../../../assets/budget-icons/security.webp') },
  { key: 'municipal', label: 'Municipal services', group: 'Home and bills', keywords: 'rates rubbish council refuse property municipal utilities', source: require('../../../../assets/budget-icons/municipal.webp') },
  { key: 'solar', label: 'Solar and backup power', group: 'Home and bills', keywords: 'solar inverter batteries loadshedding load shedding generator backup', source: require('../../../../assets/budget-icons/solar.webp') },
  { key: 'funeral-cover', label: 'Funeral cover', group: 'Health and protection', keywords: 'burial policy funeral plan memorial insurance', source: require('../../../../assets/budget-icons/funeral-cover.webp') },
];

const optionsByKey = new Map(budgetIconOptions.map((option) => [option.key, option]));
const genericBudgetIcon = optionsByKey.get(defaultBudgetIconKey)!;

// Older web and mobile entries keep their stored keys; these aliases only select artwork.
const legacyKeys = new Map<string, string>([
  ['category', 'budget'], ['restaurant', 'dining'], ['fast-food', 'takeaways'],
  ['transport', 'transportation'], ['bus', 'public-transport'], ['train', 'public-transport'],
  ['flight', 'travel'], ['utilities', 'electricity'], ['wifi', 'internet'],
  ['receipt', 'municipal'], ['payments', 'debt-repayment'], ['bank', 'budget'],
  ['card', 'credit-card'], ['cash', 'budget'], ['work', 'income'],
  ['school', 'education'], ['health', 'healthcare'], ['clothes', 'clothing'],
  ['hair', 'personal-care'], ['music', 'entertainment'], ['games', 'gaming'],
  ['repairs', 'home-maintenance'], ['support', 'family'], ['debt', 'debt-repayment'],
  ['tax', 'taxes'], ['wallet', 'budget'], ['atm', 'bank-fees'],
  ['store', 'shopping'], ['cloud', 'subscriptions'], ['laptop', 'shopping'],
  ['travel-stay', 'accommodation'], ['holiday', 'holidays'], ['cleaning', 'household'], ['charity', 'donations'],
]);

function normalizeSearch(value: string): string {
  return value.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^a-z0-9]+/g, ' ').trim();
}

export function findBudgetIcon(key?: string | null): BudgetIconOption | undefined {
  const normalized = key?.trim().toLowerCase();
  return normalized ? optionsByKey.get(legacyKeys.get(normalized) ?? normalized) : undefined;
}

/** Display a generic illustration for unknown keys without rewriting the saved value. */
export function resolveBudgetIcon(key?: string | null): BudgetIconOption {
  return findBudgetIcon(key) ?? genericBudgetIcon;
}

export function searchBudgetIcons(query: string): readonly BudgetIconOption[] {
  const terms = normalizeSearch(query).split(' ').filter(Boolean);
  return terms.length ? budgetIconOptions.filter((option) => {
    const text = normalizeSearch([option.key, option.label, option.group, option.keywords].join(' '));
    return terms.every((term) => text.includes(term));
  }) : budgetIconOptions;
}
