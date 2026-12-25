import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const source = (path) => readFileSync(new URL('../src/features/' + path, import.meta.url), 'utf8');

function evaluate(path, resolve) {
  const { outputText } = ts.transpileModule(source(path), { compilerOptions: { module: ts.ModuleKind.CommonJS } });
  const exports = {};
  new Function('require', 'exports', outputText)(resolve, exports);
  return exports;
}

const budget = evaluate('budgets/viewmodels/budgetIconCatalog.ts', (name) => name);
const catalog = evaluate('transactions/viewmodels/customCategoryIconCatalog.ts', (name) => name.endsWith('budgetIconCatalog') ? budget : name);

test('custom category icons cover the suggested individual examples without changing budget icon keys', () => {
  const { customCategoryIcons: options, findCustomCategoryIcon: find } = catalog;
  assert.ok(options.length >= 75);
  assert.equal(options.length, new Set(options.map(({ key }) => key)).size);
  for (const key of ['alcohol', 'cannabis', 'beer', 'cocktails', 'cinema', 'concerts', 'video-streaming', 'music', 'airtime', 'car-wash', 'car-insurance']) {
    assert.ok(find('custom-' + key)?.sprite, key);
    assert.equal(budget.findBudgetIcon('custom-' + key), undefined, key);
  }
  assert.equal(find('fast-food').key, budget.findBudgetIcon('fast-food').key);
  assert.equal(find('not-an-icon'), undefined);
});

test('sprite coordinates are unique and bounded, and granular keywords work after normalization', () => {
  const { customCategoryIcons, customCategoryAtlasColumns: columns, searchCustomCategoryIcons: search } = catalog;
  const sprites = customCategoryIcons.flatMap((icon) => icon.sprite ? [{ ...icon.sprite, source: icon.source }] : []);
  assert.equal(sprites.length, 96);
  assert.equal(new Set(sprites.map(({ source, row, column }) => source + ':' + row + ':' + column)).size, sprites.length);
  assert.ok(sprites.every(({ row, column }) => row >= 0 && column >= 0 && row < columns && column < columns));
  assert.ok(search('car  vâlet').some(({ key }) => key === 'custom-car-wash'));
  assert.ok(search('wi-fi').some(({ key }) => key === 'custom-broadband'));
  assert.ok(search('Craft BEER').some(({ key }) => key === 'custom-beer'));
});


test('Personal care includes searchable grooming and beauty icons without changing budget groups', () => {
  const { findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  const pairs = [
    ['barber', 'barbershop'], ['hair-salon', 'braids'], ['makeup', 'make up'], ['skincare', 'moisturiser'],
    ['nail-care', 'pedicure'], ['fragrance', 'cologne'], ['beard-care', 'razor'], ['spa', 'massage'], ['hair-products', 'shampoo'],
  ];
  const sources = pairs.map(([key, query]) => {
    const savedKey = 'custom-' + key;
    const option = find(savedKey);
    assert.equal(option.group, 'Personal care');
    assert.ok(search(query).some(({ key }) => key === savedKey));
    assert.equal(budget.findBudgetIcon(savedKey), undefined);
    return option.source;
  });
  assert.equal(new Set(sources).size, pairs.length);
  assert.equal(find('personal-care').group, 'Personal care');
  assert.equal(find('personal-care').source, budget.findBudgetIcon('personal-care').source);
  assert.notEqual(budget.findBudgetIcon('personal-care').group, 'Personal care');
});

test('Money in and Money out are searchable category icons with distinct existing artwork', () => {
  const { findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  const incoming = find('money-in');
  const outgoing = find('money-out');
  assert.equal(incoming.label, 'Money in');
  assert.equal(outgoing.label, 'Money out');
  assert.equal(incoming.group, 'Money flow');
  assert.equal(outgoing.group, incoming.group);
  assert.equal(incoming.source, budget.findBudgetIcon('income').source);
  assert.equal(outgoing.source, budget.findBudgetIcon('shopping').source);
  assert.notEqual(incoming.source, outgoing.source);
  assert.ok(search('money in').some(({ key }) => key === 'money-in'));
  assert.ok(search('outflow').some(({ key }) => key === 'money-out'));
  assert.equal(budget.findBudgetIcon('money-in'), undefined);
  assert.equal(budget.findBudgetIcon('money-out'), undefined);
});

test('additional category choices resolve by saved key and common search terms', () => {
  const { findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  for (const [key, query] of [
    ['bank-transfer', 'eft'], ['cash-withdrawal', 'atm'], ['refund', 'merchant refund'],
    ['reimbursement', 'expense claim'], ['interest-earned', 'savings yield'],
    ['debit-order', 'direct debit'], ['employee-benefits', 'employer allowance'],
    ['savings-goal', 'saving target'],
  ]) {
    assert.ok(find(key)?.source, key);
    assert.ok(search(query).some((option) => option.key === key), query);
  }
});

test('Entertainment adds distinct searchable choices without changing existing artwork keys', () => {
  const { findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  const pairs = [
    ['theatre', 'theater'], ['bowling', 'ten pin'], ['arcade', 'pinball'],
    ['museums', 'gallery'], ['board-games', 'tabletop'], ['theme-parks', 'funfair'], ['karaoke', 'singing'],
  ];
  const sources = pairs.map(([key, query]) => {
    const savedKey = 'custom-' + key;
    const option = find(savedKey);
    assert.equal(option.group, 'Entertainment');
    assert.ok(search(query).some(({ key }) => key === savedKey));
    assert.equal(budget.findBudgetIcon(savedKey), undefined);
    return option.source;
  });
  assert.equal(new Set(sources).size, pairs.length);
  assert.ok(find('custom-cinema').sprite);
});


test('vehicle icon choices are distinct and searchable under Car and transport', () => {
  const { findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  const pairs = [
    ['car-tracker', 'gps'], ['tyres', 'puncture'], ['roadside-assistance', 'towing'],
    ['licence-renewal', 'licence disc'], ['traffic-fines', 'speeding'], ['car-rental', 'vehicle hire'],
  ];
  const sources = pairs.map(([key, query]) => {
    const savedKey = 'custom-' + key;
    const option = find(savedKey);
    assert.equal(option.group, 'Car and transport');
    assert.ok(search(query).some(({ key }) => key === savedKey));
    assert.equal(budget.findBudgetIcon(savedKey), undefined);
    return option.source;
  });
  assert.equal(new Set(sources).size, pairs.length);
  assert.ok(find('custom-car-wash').sprite);
});

test('Miscellaneous offers distinct optional icons and recognises both uncategorised spellings', () => {
  const { findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  const options = search('miscellaneous').filter((option) => option.group === 'Miscellaneous' && option.key.startsWith('custom-'));
  assert.deepEqual(options.map(({ label }) => label), ["Uncategorised","Other","One-off expense","Shared expense","Adjustment","Cash purchase","Admin and paperwork"]);
  assert.equal(new Set(options.map(({ source }) => source)).size, options.length);
  for (const spelling of ['uncategorised', 'uncategorized', 'unassigned']) {
    assert.ok(search(spelling).some(({ key }) => key === 'custom-uncategorised'));
  }
  assert.equal(find('custom-uncategorised').label, 'Uncategorised');
  assert.equal(find(null), undefined);
  assert.equal(budget.findBudgetIcon('custom-uncategorised'), undefined);
});

test('Lifestyle outing icons are distinct, searchable and coexist with the existing Lifestyle choices', () => {
  const { findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  const pairs = [
    ['going-out', 'nightlife'], ['sightseeing', 'guided tour'], ['day-trips', 'excursion'],
    ['outdoor-outings', 'picnic'], ['markets', 'farmers market'],
  ];
  const sources = pairs.map(([key, query]) => {
    const savedKey = 'custom-' + key;
    const option = find(savedKey);
    assert.equal(option.group, 'Lifestyle');
    assert.ok(search(query).some(({ key }) => key === savedKey));
    assert.equal(budget.findBudgetIcon(savedKey), undefined);
    return option.source;
  });
  assert.equal(new Set(sources).size, pairs.length);
  assert.equal(find('shopping').group, 'Shopping');
  assert.equal(find('custom-theatre').group, 'Entertainment');
});

test('the transaction catalogue audits all reused icons into separate, predictable sections', () => {
  const { customCategoryIcons: icons, findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  const assignments = {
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
  for (const [section, keys] of Object.entries(assignments)) {
    for (const key of keys) {
      assert.equal(find(key).group, section, key);
      assert.equal(find(key).source, budget.findBudgetIcon(key).source, key);
    }
  }
  assert.deepEqual(Object.values(assignments).flat().sort(), budget.budgetIconOptions.map(({ key }) => key).sort());
  assert.deepEqual([...new Set(icons.map(({ group }) => group))], Object.keys(assignments));
  assert.equal(find('custom-tea').group, 'Food');
  assert.equal(find('custom-cannabis').group, 'Cannabis');
  assert.equal(find('custom-prescriptions').group, 'Health');
  assert.equal(find('employee-benefits').group, 'Income');
  assert.equal(find('savings-goal').group, 'Savings and investments');
  assert.equal(find('utilities').group, 'Utilities');
  assert.equal(budget.findBudgetIcon('utilities').group, 'Home and bills');
  assert.deepEqual(search('utilities').filter(({ group }) => group === 'Utilities').map(({ key }) => key).sort(),
    ['electricity', 'municipal', 'solar', 'water']);
});

test('Education and Family have comprehensive distinct icons with stable searchable keys', () => {
  const { findCustomCategoryIcon: find, searchCustomCategoryIcons: search, customCategoryIcons } = catalog;
  const choices = {
  "Education": [
    [
      "school-fees",
      "School fees"
    ],
    [
      "university-fees",
      "University and college fees"
    ],
    [
      "stationery",
      "Stationery"
    ],
    [
      "textbooks",
      "Textbooks and study materials"
    ],
    [
      "school-transport",
      "School transport"
    ],
    [
      "tutoring",
      "Tutoring and extra lessons"
    ],
    [
      "exam-fees",
      "Exam fees"
    ],
    [
      "online-learning",
      "Online courses"
    ],
    [
      "school-meals",
      "School meals"
    ],
    [
      "school-trips",
      "School trips"
    ],
    [
      "school-supplies",
      "School supplies"
    ],
    [
      "admission-fees",
      "Admission and registration"
    ],
    [
      "learning-devices",
      "Learning devices"
    ],
    [
      "extracurricular",
      "Extracurricular activities"
    ],
    [
      "student-accommodation",
      "Student accommodation"
    ],
    [
      "certificates",
      "Certificates and qualifications"
    ]
  ],
  "Family": [
    [
      "baby-essentials",
      "Baby essentials"
    ],
    [
      "nappies",
      "Nappies and wipes"
    ],
    [
      "baby-food",
      "Baby food and formula"
    ],
    [
      "baby-equipment",
      "Baby equipment"
    ],
    [
      "child-maintenance",
      "Child maintenance"
    ],
    [
      "pocket-money",
      "Pocket money"
    ],
    [
      "toys",
      "Toys and games"
    ],
    [
      "babysitting",
      "Babysitting"
    ],
    [
      "family-support",
      "Family support"
    ],
    [
      "elder-care",
      "Elder care"
    ],
    [
      "family-outings",
      "Family outings"
    ],
    [
      "birthdays",
      "Birthdays"
    ],
    [
      "family-celebrations",
      "Family celebrations"
    ],
    [
      "dependant-health",
      "Dependant health"
    ],
    [
      "family-travel",
      "Family travel"
    ],
    [
      "nursery-furniture",
      "Nursery furniture"
    ]
  ]
};
  for (const [section, pairs] of Object.entries(choices)) {
    const icons = pairs.map(([key, label]) => {
      const option = find('custom-' + key);
      assert.equal(option.group, section);
      assert.equal(option.label, label);
      assert.ok(search(label).some(({ key }) => key === option.key));
      assert.equal(budget.findBudgetIcon(option.key), undefined);
      return option;
    });
    const unique = icons.map(({ source, sprite }) => source + ':' + (sprite ? sprite.row + ':' + sprite.column : 'single'));
    assert.equal(new Set(unique).size, pairs.length);
    assert.ok(customCategoryIcons.filter(({ group }) => group === section).length >= 18);
  }
});

test('professional Education and Subscriptions cover distinct, searchable category illustrations', () => {
  const { findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  const collections = {"Education":[["professional-certification","Professional certification"],["certification-exams","Certification exams"],["exam-preparation","Exam preparation"],["workplace-training","Workplace training"],["workshops","Workshops"],["professional-conferences","Professional conferences"],["professional-membership","Professional membership"],["professional-licences","Professional licences and registration"],["cpd","Continuing professional development (CPD)"],["technical-bootcamps","Technical bootcamps"],["career-coaching","Career coaching"],["leadership-development","Leadership development"],["professional-learning","Professional learning platforms"],["industry-publications","Industry publications"],["skills-assessment","Skills assessments"],["apprenticeships","Apprenticeships and learnerships"]],"Subscriptions":[["video-subscription","Video and TV subscription"],["music-subscription","Music subscription"],["gaming-subscription","Gaming subscription"],["cloud-storage-subscription","Cloud storage subscription"],["software-subscription","Software subscription"],["ai-subscription","AI subscription"],["news-subscription","News and magazines subscription"],["gym-membership","Gym and fitness membership"],["mobile-subscription","Mobile subscription"],["internet-subscription","Internet subscription"],["vpn-subscription","VPN and privacy subscription"],["hosting-subscription","Web hosting subscription"],["learning-subscription","Learning subscription"],["reading-subscription","E-books and audiobooks subscription"],["delivery-membership","Delivery membership"],["meal-kit-subscription","Meal kit subscription"]]};
  for (const [section, choices] of Object.entries(collections)) {
    const cells = choices.map(([key, label]) => {
      const option = find('custom-' + key);
      assert.equal(option.group, section);
      assert.equal(option.label, label);
      assert.ok(search(label).some(item => item.key === option.key));
      assert.equal(budget.findBudgetIcon(option.key), undefined);
      return option.source + ':' + option.sprite.row + ':' + option.sprite.column;
    });
    assert.equal(new Set(cells).size, choices.length);
  }
  assert.ok(search('certification').some(({ key }) => key === 'custom-professional-certification'));
  assert.ok(search('CPD').some(({ key }) => key === 'custom-cpd'));
  assert.ok(search('ChatGPT').some(({ key }) => key === 'custom-ai-subscription'));
});

test('Friends offers sixteen distinct and searchable illustrations in its own section', () => {
  const { customCategoryIcons, findCustomCategoryIcon: find, searchCustomCategoryIcons: search } = catalog;
  const pairs = [
    ['friends', 'friendship'], ['friends-coffee', 'catch up'], ['friends-dining', 'brunch'],
    ['friends-drinks', 'pub'], ['friends-events', 'festival'], ['friends-gaming', 'multiplayer'],
    ['friends-picnic', 'braai'], ['friends-trips', 'road trip'], ['friends-gifts', 'friendship bracelet'],
    ['friends-birthdays', 'birthday'], ['friends-support', 'emergency support'], ['friends-lending', 'personal loan'],
    ['friends-repayments', 'pay back'], ['friends-shared-bills', 'split bill'],
    ['friends-celebrations', 'get together'], ['friends-hosting', 'home gathering'],
  ];
  const friends = customCategoryIcons.filter(({ group }) => group === 'Friends');
  assert.equal(friends.length, pairs.length);
  for (const [index, [key, query]] of pairs.entries()) {
    const option = find('custom-' + key);
    assert.equal(option, friends[index]);
    assert.equal(option.group, 'Friends');
    assert.equal(option.source, '../../../../assets/category-icons/friends.webp');
    assert.deepEqual(option.sprite, { column: index % 4, row: Math.floor(index / 4) });
    assert.ok(search(query).some(({ key }) => key === option.key), query);
  }
});
