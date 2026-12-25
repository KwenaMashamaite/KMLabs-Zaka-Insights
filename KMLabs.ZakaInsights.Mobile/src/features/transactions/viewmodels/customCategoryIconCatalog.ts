import type { BudgetIconOption } from '../../budgets/models/BudgetIconOption';
import { budgetIconOptions, findBudgetIcon } from '../../budgets/viewmodels/budgetIconCatalog';

export interface CustomCategoryIconOption extends BudgetIconOption {
  sprite?: { column: number; row: number };
}

export const customCategoryAtlasColumns = 4;

const atlas = require('../../../../assets/category-icons/granular.webp');

// Row-major coordinates in the transparent atlas. The keys are persisted identifiers.
const granular = [
  ['alcohol', 'Alcohol', 'Drinks', 'wine spirits liquor drinks'],
  ['cannabis', 'Cannabis', 'Cannabis', 'hemp dispensary cbd'],
  ['beer', 'Beer', 'Drinks', 'lager brewery ale draught craft'],
  ['cocktails', 'Cocktails', 'Drinks', 'mixed drinks martini mocktails'],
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
  ['tea', 'Tea', 'Food', 'chai rooibos tea shop hot drinks'],
  ['prescriptions', 'Prescriptions', 'Health', 'medicine medicines medication pharmacy chronic prescription'],
] as const;

const granularIcons: CustomCategoryIconOption[] = granular.map(([key, label, group, keywords], index) => ({
  key: 'custom-' + key, label, group, keywords, source: atlas,
  sprite: { column: index % customCategoryAtlasColumns, row: Math.floor(index / customCategoryAtlasColumns) },
}));

const personalCareIcons: CustomCategoryIconOption[] = [
  { key: 'custom-barber', label: 'Barber', group: 'Personal care', keywords: 'barbershop fade lineup men haircut buzz cut clipper',
    source: require('../../../../assets/category-icons/personal-care/barber.webp') },
  { key: 'custom-hair-salon', label: 'Hair salon', group: 'Personal care', keywords: 'hairdresser haircut styling braids weave extensions colouring colour blow dry',
    source: require('../../../../assets/category-icons/personal-care/hair-salon.webp') },
  { key: 'custom-makeup', label: 'Makeup', group: 'Personal care', keywords: 'make up cosmetics lipstick mascara foundation eyeshadow beauty',
    source: require('../../../../assets/category-icons/personal-care/makeup.webp') },
  { key: 'custom-skincare', label: 'Skincare', group: 'Personal care', keywords: 'skin care cleanser moisturiser moisturizer sunscreen serum lotion skincare products',
    source: require('../../../../assets/category-icons/personal-care/skincare.webp') },
  { key: 'custom-nail-care', label: 'Nail care', group: 'Personal care', keywords: 'nails manicure pedicure nail salon acrylic gel polish',
    source: require('../../../../assets/category-icons/personal-care/nail-care.webp') },
  { key: 'custom-fragrance', label: 'Fragrance', group: 'Personal care', keywords: 'perfume cologne aftershave scent eau de toilette parfum',
    source: require('../../../../assets/category-icons/personal-care/fragrance.webp') },
  { key: 'custom-beard-care', label: 'Beard and shaving', group: 'Personal care', keywords: 'beard trim beard oil shaving razor grooming beard care',
    source: require('../../../../assets/category-icons/personal-care/beard-care.webp') },
  { key: 'custom-spa', label: 'Spa and massage', group: 'Personal care', keywords: 'massage spa wellness treatment facial salon relaxation',
    source: require('../../../../assets/category-icons/personal-care/spa.webp') },
  { key: 'custom-hair-products', label: 'Hair products', group: 'Personal care', keywords: 'shampoo conditioner hair oil gel hair care products',
    source: require('../../../../assets/category-icons/personal-care/hair-products.webp') },
];

// Browsing sections for the shared financial illustrations.
const sectionBudgetKeys: Readonly<Record<string, readonly string[]>> = {
  'Food': ['groceries', 'dining', 'takeaways', 'coffee'],
  'Household': ['household', 'laundry'],
  'Home': ['home', 'rent', 'mortgage', 'home-maintenance', 'security'],
  'Utilities': ['electricity', 'water', 'municipal', 'solar'],
  'Phone and internet': ['phone', 'internet'],
  'Car and transport': ['transportation', 'fuel', 'car-payment', 'car-maintenance', 'parking', 'tolls', 'public-transport', 'ride-hailing'],
  'Travel': ['travel', 'accommodation', 'holidays'],
  'Lifestyle': [],
  'Shopping': ['shopping', 'clothing'],
  'Personal care': ['personal-care'],
  'Entertainment': ['entertainment', 'events', 'gaming', 'streaming', 'books'],
  'Fitness and sport': ['fitness', 'sports'],
  'Subscriptions': ['subscriptions'],
  'Drinks': [],
  'Cannabis': [],
  'Health': ['healthcare', 'medical-aid', 'pharmacy', 'dental'],
  'Insurance': ['insurance', 'funeral-cover'],
  'Family': ['family', 'childcare'],
  'Friends': [],
  'Education': ['education', 'school-uniform'],
  'Pets': ['pets'],
  'Giving': ['gifts', 'donations'],
  'Money flow': [],
  'Income': ['income', 'bonus'],
  'Savings and investments': ['savings', 'emergency-fund', 'investments', 'retirement'],
  'Banking and credit': ['bank-fees', 'credit-card', 'loan', 'debt-repayment'],
  'Taxes': ['taxes'],
  'Miscellaneous': ['budget'],
};
const groupByBudgetKey = new Map<string, string>();
for (const [section, keys] of Object.entries(sectionBudgetKeys)) {
  for (const key of keys) groupByBudgetKey.set(key, section);
}

const generalIcons: CustomCategoryIconOption[] = budgetIconOptions.map((option) => ({
  ...option,
  group: groupByBudgetKey.get(option.key) ?? 'Miscellaneous',
}));

const vehicleIcons: CustomCategoryIconOption[] = [
  { key: 'custom-car-tracker', label: 'Car tracker', group: 'Car and transport', keywords: 'vehicle tracking tracker GPS telematics tracking subscription stolen vehicle recovery',
    source: require('../../../../assets/category-icons/vehicle/car-tracker.webp') },
  { key: 'custom-tyres', label: 'Tyres and wheels', group: 'Car and transport', keywords: 'tire tyre wheel alloy alignment balancing puncture retread',
    source: require('../../../../assets/category-icons/vehicle/tyres.webp') },
  { key: 'custom-roadside-assistance', label: 'Roadside assistance', group: 'Car and transport', keywords: 'roadside assist towing breakdown tow truck recovery jump start emergency vehicle',
    source: require('../../../../assets/category-icons/vehicle/roadside-assistance.webp') },
  { key: 'custom-licence-renewal', label: 'Vehicle licence renewal', group: 'Car and transport', keywords: 'car licence license disc registration roadworthy testing annual renewal vehicle plate',
    source: require('../../../../assets/category-icons/vehicle/licence-renewal.webp') },
  { key: 'custom-traffic-fines', label: 'Traffic fines', group: 'Car and transport', keywords: 'traffic ticket speeding fine infringement penalty parking fine',
    source: require('../../../../assets/category-icons/vehicle/traffic-fines.webp') },
  { key: 'custom-car-rental', label: 'Car rental', group: 'Car and transport', keywords: 'vehicle hire rental car car hire rental deposit keys',
    source: require('../../../../assets/category-icons/vehicle/car-rental.webp') },
];

const moneyFlowIcons: CustomCategoryIconOption[] = [
  { key: 'money-in', label: 'Money in', group: 'Money flow', keywords: 'inflow incoming credit received deposit income',
    source: require('../../../../assets/budget-icons/income.webp') },
  { key: 'money-out', label: 'Money out', group: 'Money flow', keywords: 'outflow outgoing debit paid expense withdrawal spending',
    source: require('../../../../assets/budget-icons/shopping.webp') },
  { key: 'bank-transfer', label: 'Bank transfer', group: 'Money flow', keywords: 'eft payment transfer between accounts send receive',
    source: require('../../../../assets/about/transfer.webp') },
  { key: 'cash-withdrawal', label: 'Cash withdrawal', group: 'Money flow', keywords: 'atm cash out notes cash machine',
    source: require('../../../../assets/feature-icons/wallet.webp') },
  { key: 'refund', label: 'Refund', group: 'Money flow', keywords: 'reversal returned purchase merchant refund',
    source: require('../../../../assets/feature-icons/refresh.webp') },
  { key: 'reimbursement', label: 'Reimbursement', group: 'Money flow', keywords: 'expense claim repayment receipt',
    source: require('../../../../assets/feature-icons/receipt.webp') },
  { key: 'interest-earned', label: 'Interest earned', group: 'Income', keywords: 'interest savings yield bank earnings',
    source: require('../../../../assets/feature-icons/chart.webp') },
  { key: 'debit-order', label: 'Debit order', group: 'Money flow', keywords: 'direct debit recurring automatic scheduled payment',
    source: require('../../../../assets/feature-icons/calendar.webp') },
  { key: 'employee-benefits', label: 'Employee benefits', group: 'Income', keywords: 'work employer allowance perks compensation',
    source: require('../../../../assets/about/benefits.webp') },
  { key: 'savings-goal', label: 'Savings goal', group: 'Savings and investments', keywords: 'saving target set aside goal contribution',
    source: require('../../../../assets/about/goal.webp') },
];

const entertainmentIcons: CustomCategoryIconOption[] = [
  { key: 'custom-theatre', label: 'Theatre', group: 'Entertainment', keywords: 'theater stage musical drama play performing arts',
    source: require('../../../../assets/category-icons/entertainment/theatre.webp') },
  { key: 'custom-bowling', label: 'Bowling', group: 'Entertainment', keywords: 'ten pin bowling alley lanes strike',
    source: require('../../../../assets/category-icons/entertainment/bowling.webp') },
  { key: 'custom-arcade', label: 'Arcades', group: 'Entertainment', keywords: 'arcade games amusement joystick pinball game centre',
    source: require('../../../../assets/category-icons/entertainment/arcade.webp') },
  { key: 'custom-museums', label: 'Museums and galleries', group: 'Entertainment', keywords: 'museum gallery art exhibit exhibition cultural heritage',
    source: require('../../../../assets/category-icons/entertainment/museums.webp') },
  { key: 'custom-board-games', label: 'Board games', group: 'Entertainment', keywords: 'tabletop board game dice cards chess hobby social',
    source: require('../../../../assets/category-icons/entertainment/board-games.webp') },
  { key: 'custom-theme-parks', label: 'Theme parks', group: 'Entertainment', keywords: 'amusement park funfair carnival ferris wheel rides water park',
    source: require('../../../../assets/category-icons/entertainment/theme-parks.webp') },
  { key: 'custom-karaoke', label: 'Karaoke', group: 'Entertainment', keywords: 'sing singing karaoke microphone',
    source: require('../../../../assets/feature-icons/microphone.webp') },
];

const miscellaneousIcons: CustomCategoryIconOption[] = [
  { key: 'custom-uncategorised', label: 'Uncategorised', group: 'Miscellaneous', keywords: 'uncategorized unclassified unassigned unknown no category',
    source: require('../../../../assets/about/tag.webp') },
  { key: 'custom-other', label: 'Other', group: 'Miscellaneous', keywords: 'misc miscellaneous general catch all',
    source: require('../../../../assets/feature-icons/more.webp') },
  { key: 'custom-one-off-expense', label: 'One-off expense', group: 'Miscellaneous', keywords: 'one time irregular occasional special expense',
    source: require('../../../../assets/feature-icons/calendar.webp') },
  { key: 'custom-shared-expense', label: 'Shared expense', group: 'Miscellaneous', keywords: 'split bill shared costs group expense',
    source: require('../../../../assets/feature-icons/split.webp') },
  { key: 'custom-adjustment', label: 'Adjustment', group: 'Miscellaneous', keywords: 'correction reconciliation manual adjustment',
    source: require('../../../../assets/feature-icons/edit.webp') },
  { key: 'custom-cash-purchase', label: 'Cash purchase', group: 'Miscellaneous', keywords: 'cash payment notes coins cash purchase',
    source: require('../../../../assets/feature-icons/wallet.webp') },
  { key: 'custom-admin-and-paperwork', label: 'Admin and paperwork', group: 'Miscellaneous', keywords: 'administration forms paperwork filing document',
    source: require('../../../../assets/about/documents.webp') },
];

const lifestyleIcons: CustomCategoryIconOption[] = [
  { key: 'custom-going-out', label: 'Going out', group: 'Lifestyle', keywords: 'night out nightlife social outings out and about dancing clubs bars lounge',
    source: require('../../../../assets/category-icons/lifestyle/going-out.webp') },
  { key: 'custom-sightseeing', label: 'Sightseeing', group: 'Lifestyle', keywords: 'sight seeing landmark visitor attraction city tour guided tour scenic viewpoints tourist',
    source: require('../../../../assets/category-icons/lifestyle/sightseeing.webp') },
  { key: 'custom-day-trips', label: 'Day trips', group: 'Lifestyle', keywords: 'day out day trip short trip weekend excursion getaway road trip backpack',
    source: require('../../../../assets/category-icons/lifestyle/day-trips.webp') },
  { key: 'custom-outdoor-outings', label: 'Outdoor outings', group: 'Lifestyle', keywords: 'hiking trail outdoors nature reserve park picnic walking scenic outdoor',
    source: require('../../../../assets/category-icons/lifestyle/outdoor-outings.webp') },
  { key: 'custom-markets', label: 'Markets', group: 'Lifestyle', keywords: 'markets flea market farmers market craft stalls market food market',
    source: require('../../../../assets/category-icons/lifestyle/markets.webp') },
];

// Additional 4×4 atlases keep the persisted icon keys independent of the budget catalogue.
const educationAtlas = require('../../../../assets/category-icons/education.webp');
const familyAtlas = require('../../../../assets/category-icons/family.webp');
const educationChoices = [
  ["school-fees","School fees","school tuition primary secondary high school private public school fees"],
  ["university-fees","University and college fees","university varsity college tertiary tuition TVET degree diploma NSFAS"],
  ["stationery","Stationery","pencils pens erasers ruler notebooks stationery school stationery"],
  ["textbooks","Textbooks and study materials","textbooks workbooks study guides academic books reading course materials"],
  ["school-transport","School transport","school bus scholar transport shuttle school lift commute"],
  ["tutoring","Tutoring and extra lessons","tutor private lessons extra classes maths tutoring academic support"],
  ["exam-fees","Exam fees","examination testing assessment matric rewrite supplementary exams"],
  ["online-learning","Online courses","e-learning elearning distance learning course online classes udemy training"],
  ["school-meals","School meals","lunch lunchbox tuckshop school canteen packed lunch"],
  ["school-trips","School trips","educational excursion camp field trip outing"],
  ["school-supplies","School supplies","school bag backpack pencil case bookbag school equipment"],
  ["admission-fees","Admission and registration","application registration enrolment enrollment admission fees"],
  ["learning-devices","Learning devices","student tablet laptop computer stylus calculator device"],
  ["extracurricular","Extracurricular activities","after school sport music arts clubs extra mural extramurals activities"],
  ["student-accommodation","Student accommodation","student residence res dorm dormitory boarding hostel student housing"],
  ["certificates","Certificates and qualifications","certificate diploma qualification graduation transcripts professional certification"],
] as const;
const familyChoices = [
  ["baby-essentials","Baby essentials","baby bottle feeding newborn infant essentials dummy pacifier"],
  ["nappies","Nappies and wipes","diaper nappies wet wipes baby hygiene"],
  ["baby-food","Baby food and formula","baby formula infant food toddler food puree"],
  ["baby-equipment","Baby equipment","pram stroller pushchair car seat baby carrier equipment"],
  ["child-maintenance","Child maintenance","child support maintenance payment parental obligation co parenting allowance"],
  ["pocket-money","Pocket money","child allowance kids spending money pocket money"],
  ["toys","Toys and games","kids toys toddler toys teddy bear play games"],
  ["babysitting","Babysitting","babysitter supervision childcare child minder nanny aftercare"],
  ["family-support","Family support","parents relatives sibling support remittance dependants family responsibility"],
  ["elder-care","Elder care","elderly parent grandparent senior care frail care caregiver"],
  ["family-outings","Family outings","family day out picnic family activities children outings"],
  ["birthdays","Birthdays","birthday party cake candles celebration kids birthday"],
  ["family-celebrations","Family celebrations","family occasions gatherings anniversary ceremony invitations party"],
  ["dependant-health","Dependant health","child medical parent medical dependent dependant care health expenses"],
  ["family-travel","Family travel","family holiday relative visit children transport family vacation"],
  ["nursery-furniture","Nursery furniture","baby cot crib nursery furniture changing table bassinet"],
] as const;

function atlasChoices(group: string, source: BudgetIconOption['source'], choices: readonly (readonly [string, string, string])[]): CustomCategoryIconOption[] {
  return choices.map(([key, label, keywords], index) => ({
    key: 'custom-' + key, label, group, keywords, source,
    sprite: { column: index % customCategoryAtlasColumns, row: Math.floor(index / customCategoryAtlasColumns) },
  }));
}

const educationIcons = atlasChoices('Education', educationAtlas, educationChoices);
const familyIcons = atlasChoices('Family', familyAtlas, familyChoices);

const professionalAtlas = require('../../../../assets/category-icons/professional-development.webp');
const subscriptionsAtlas = require('../../../../assets/category-icons/subscriptions.webp');
const professionalChoices = [
  ["professional-certification","Professional certification","professional industry certification certification fee accreditation credentials AWS Azure Microsoft CompTIA"],
  ["certification-exams","Certification exams","professional certification test exam voucher testing proctored exam"],
  ["exam-preparation","Exam preparation","certification study prep revision practice exams study materials"],
  ["workplace-training","Workplace training","employee training employer work on the job corporate learning skills development"],
  ["workshops","Workshops","practical workshops hands-on training masterclass"],
  ["professional-conferences","Professional conferences","conference convention summit industry event speaker networking seminar"],
  ["professional-membership","Professional membership","professional body association membership institute annual dues SAICA ECSA"],
  ["professional-licences","Professional licences and registration","professional license registration practicing licence council renewal HPCSA SACE"],
  ["cpd","Continuing professional development (CPD)","CPD continuing professional development credits points hours continuous education"],
  ["technical-bootcamps","Technical bootcamps","coding bootcamp developer technical training programming engineering"],
  ["career-coaching","Career coaching","mentoring coaching career counselling guidance professional development"],
  ["leadership-development","Leadership development","management training leadership team lead supervisor development executive training"],
  ["professional-learning","Professional learning platforms","professional learning subscription training platform Pluralsight LinkedIn learning"],
  ["industry-publications","Industry publications","research professional journal industry publications standards journals"],
  ["skills-assessment","Skills assessments","competency assessment aptitude test skills evaluation proficiency test"],
  ["apprenticeships","Apprenticeships and learnerships","apprenticeship learnership trade qualification vocational training internship"],
] as const;
const subscriptionChoices = [
  ["video-subscription","Video and TV subscription","streaming Netflix DSTV Showmax Disney movies video recurring"],
  ["music-subscription","Music subscription","Spotify Apple Music YouTube music streaming audio recurring"],
  ["gaming-subscription","Gaming subscription","Xbox Game Pass PlayStation Plus Nintendo gaming subscription"],
  ["cloud-storage-subscription","Cloud storage subscription","cloud backup iCloud Google One Dropbox OneDrive storage recurring"],
  ["software-subscription","Software subscription","software applications SaaS Microsoft 365 Adobe app license subscription"],
  ["ai-subscription","AI subscription","AI artificial intelligence ChatGPT Claude Gemini Copilot assistant subscription"],
  ["news-subscription","News and magazines subscription","newspaper journalism news digital magazine subscription"],
  ["gym-membership","Gym and fitness membership","gym fitness club yoga pilates exercise membership recurring"],
  ["mobile-subscription","Mobile subscription","cellphone mobile plan contract airtime data monthly"],
  ["internet-subscription","Internet subscription","fibre wifi broadband ISP internet monthly recurring"],
  ["vpn-subscription","VPN and privacy subscription","VPN virtual private network privacy security recurring"],
  ["hosting-subscription","Web hosting subscription","server cloud hosting domain website VPS hosting development recurring"],
  ["learning-subscription","Learning subscription","online classes learning platform education courses subscription"],
  ["reading-subscription","E-books and audiobooks subscription","Kindle Audible ebooks audiobook book reading recurring subscription"],
  ["delivery-membership","Delivery membership","delivery membership shipping free delivery recurring online shopping"],
  ["meal-kit-subscription","Meal kit subscription","meal kit weekly groceries subscription food box recurring meals"],
] as const;
const professionalIcons = atlasChoices('Education', professionalAtlas, professionalChoices);
const subscriptionIcons = atlasChoices('Subscriptions', subscriptionsAtlas, subscriptionChoices);

const friendsAtlas = require('../../../../assets/category-icons/friends.webp');
const friendsChoices = [
  ['friends', 'Friends', 'friendship mates pals buddies social circle general friends allowance'],
  ['friends-coffee', 'Coffee with friends', 'catch up café tea coffee meet up chat'],
  ['friends-dining', 'Dining with friends', 'restaurant lunch dinner brunch meals eating out'],
  ['friends-drinks', 'Drinks with friends', 'bar pub cocktails beers drinks night out'],
  ['friends-events', 'Events with friends', 'cinema concert tickets shows festival entertainment'],
  ['friends-gaming', 'Gaming with friends', 'games multiplayer board games gaming arcade'],
  ['friends-picnic', 'Picnics with friends', 'picnic park outdoors outdoor gatherings braai'],
  ['friends-trips', 'Trips with friends', 'group travel holidays getaway road trip vacation'],
  ['friends-gifts', 'Gifts for friends', 'present friendship bracelet thank you surprise giving'],
  ['friends-birthdays', 'Friends’ birthdays', 'birthday party celebration cake gift'],
  ['friends-support', 'Supporting friends', 'help a friend emergency support contribution assistance'],
  ['friends-lending', 'Lending to friends', 'personal loan lend advance borrowed cash financial help'],
  ['friends-repayments', 'Friend repayments', 'repayment pay back settle debt reimburse refund'],
  ['friends-shared-bills', 'Shared bills', 'split bill share expenses group payment cost sharing settle up'],
  ['friends-celebrations', 'Celebrations with friends', 'party get together social celebration special occasion'],
  ['friends-hosting', 'Hosting friends', 'friends over house visit home gathering entertaining guests'],
] as const;
const friendsIcons = atlasChoices('Friends', friendsAtlas, friendsChoices);

const artworkOptions: CustomCategoryIconOption[] = [...moneyFlowIcons, ...granularIcons, ...vehicleIcons, ...entertainmentIcons, ...lifestyleIcons, ...personalCareIcons, ...educationIcons, ...professionalIcons, ...familyIcons, ...friendsIcons, ...subscriptionIcons, ...generalIcons, ...miscellaneousIcons];
const sectionOrder = new Map(Object.keys(sectionBudgetKeys).map((section, index) => [section, index]));
const sectionRank = (section: string) => sectionOrder.get(section) ?? sectionOrder.size;
export const customCategoryIcons: readonly CustomCategoryIconOption[] = artworkOptions
  .sort((left, right) => sectionRank(left.group) - sectionRank(right.group));

const iconsByKey = new Map(customCategoryIcons.map((option) => [option.key, option]));
function normalize(value: string): string {
  return value.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^a-z0-9]+/g, ' ').trim();
}

export function findCustomCategoryIcon(key?: string | null): CustomCategoryIconOption | undefined {
  const normalizedKey = key?.trim().toLowerCase() ?? '';
  const exact = iconsByKey.get(normalizedKey);
  if (exact) return exact;
  const legacy = findBudgetIcon(key);
  return legacy ? iconsByKey.get(legacy.key) : undefined;
}

export function searchCustomCategoryIcons(query: string): readonly CustomCategoryIconOption[] {
  const terms = normalize(query).split(' ').filter(Boolean);
  return terms.length ? customCategoryIcons.filter((option) => {
    const text = normalize([option.label, option.group, option.keywords, option.key].join(' '));
    return terms.every((term) => text.includes(term));
  }) : customCategoryIcons;
}
