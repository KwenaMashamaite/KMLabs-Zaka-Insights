import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const file = (path) => new URL('../src/features/' + path, import.meta.url);
const read = (path) => readFileSync(file(path), 'utf8');
const jsx = (type, props) => ({ type, props });
const compile = (path, requireModule) => {
  const module = { exports: {} };
  const { outputText } = ts.transpileModule(read(path), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  });
  new Function('require', 'exports', 'module', outputText)(requireModule, module.exports, module);
  return module.exports;
};
const basePath = 'budgets/viewmodels/budgetIconCatalog.ts';
const categoryPath = 'transactions/viewmodels/customCategoryIconCatalog.ts';
const budgetPath = 'budgets/viewmodels/budgetItemIconCatalog.ts';
const artworkPath = 'transactions/presentation/components/TransactionCategoryBadge.tsx';
const asset = (path, source) => {
  assert.ok(existsSync(new URL(path, file(source))), path);
  return new URL(path, file(source)).pathname;
};
const base = compile(basePath, path => asset(path, basePath));
const categories = compile(categoryPath, path => path.endsWith('budgetIconCatalog') ? base : asset(path, categoryPath));
const budget = compile(budgetPath, path => path.endsWith('customCategoryIconCatalog') ? categories : base);
const artwork = compile(artworkPath, path => {
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    'react-native': { Image: 'Image', View: 'View', Text: 'Text', StyleSheet: { create: value => value } },
    budgetIconCatalog: base,
    customCategoryIconCatalog: categories,
    AppArtwork: { AppArtwork: 'AppArtwork' },
    CategoryIconPreferences: {},
    AppThemeProvider: {},
    layoutTokens: { spacing: {}, radius: {}, typography: {} },
  };
  return modules[path] ?? modules[path.split('/').at(-1)];
});
const { BudgetItemIcon } = compile('budgets/presentation/components/BudgetItemIcon.tsx', path => {
  if (path === 'react/jsx-runtime') return { jsx, jsxs: jsx };
  if (path.endsWith('TransactionCategoryBadge')) return artwork;
  if (path.endsWith('budgetItemIconCatalog')) return budget;
  throw Error(path);
});

test('budget options use the complete existing financial artwork catalogue with storage-safe keys', () => {
  const options = budget.searchBudgetItemIcons('');
  assert.equal(options, categories.customCategoryIcons);
  assert.ok(options.length > 64);
  assert.equal(options.length, new Set(options.map(option => option.key)).size);
  for (const option of options) {
    assert.match(option.key, /^[a-z][a-z0-9-]{0,39}$/);
    assert.equal(budget.findBudgetItemIcon(option.key), option);
    assert.equal(budget.resolveBudgetItemIcon(option.key), option);
  }
  for (const old of base.budgetIconOptions) {
    assert.equal(budget.resolveBudgetItemIcon(old.key).source, old.source);
  }
});

test('budget icon search includes expanded sections and keywords', () => {
  for (const [query, key] of [
    ['certification', 'custom-professional-certification'],
    ['nappies', 'custom-nappies'],
    ['ChatGPT', 'custom-ai-subscription'],
    ['barbershop', 'custom-barber'],
    ['nightlife', 'custom-going-out'],
    ['gps', 'custom-car-tracker'],
    ['cocktails', 'custom-cocktails'],
    ['money out', 'money-out'],
    ['uncategorized', 'custom-uncategorised'],
  ]) {
    assert.ok(budget.searchBudgetItemIcons(query).some(option => option.key === key), query);
  }
  assert.equal(budget.searchBudgetItemIcons('no-matching-icon').length, 0);
});

test('existing and unknown saved values preserve legacy artwork and fallback', () => {
  for (const key of ['restaurant', 'fast-food', 'wifi', 'bus', 'health', 'travel-stay', 'atm', 'clothes', 'music']) {
    assert.equal(budget.resolveBudgetItemIcon(key).source, base.resolveBudgetIcon(key).source, key);
  }
  assert.equal(budget.findBudgetItemIcon('unknown-icon'), undefined);
  assert.equal(budget.resolveBudgetItemIcon('unknown-icon').key, base.defaultBudgetIconKey);
  assert.equal(budget.resolveBudgetItemIcon(null).key, base.defaultBudgetIconKey);
});

test('budget illustrations render the selected asset or exact atlas cell for each catalogue option', () => {
  for (const option of budget.searchBudgetItemIcons('')) {
    const element = BudgetItemIcon({ icon: option.key, size: 32 });
    assert.equal(element.type, artwork.TransactionCategoryArtwork);
    const result = element.type(element.props);
    if (option.sprite) {
      assert.equal(result.type, 'View', option.key);
      const image = result.props.children;
      assert.equal(result.props.style.overflow, 'hidden');
      assert.equal(image.props.source, option.source, option.key);
      assert.equal(image.props.style.left, -option.sprite.column * 32, option.key);
      assert.equal(image.props.style.top, -option.sprite.row * 32, option.key);
      assert.equal(image.props.style.width, 32 * categories.customCategoryAtlasColumns);
    } else {
      assert.equal(result.type, 'Image', option.key);
      assert.equal(result.props.source, option.source, option.key);
    }
  }
});

test('add and edit use expanded search and the saved key for form labels, previews and budget cards', () => {
  const picker = read('budgets/presentation/components/BudgetIconPicker.tsx');
  const form = read('budgets/presentation/BudgetItemFormView.tsx');
  assert.match(picker, /searchBudgetItemIcons\(query\)/);
  assert.match(picker, /findBudgetItemIcon\(draft\)/);
  assert.match(picker, /onSelect\(draft\)/);
  assert.match(form, /resolveBudgetItemIcon\(model.icon\).label/);
  assert.match(form, /BudgetItemIcon icon=\{model.icon\}/);
  assert.match(form, /BudgetIconPicker selected=\{model.icon\} onSelect=\{model.setIcon\}/);
  assert.match(read('budgets/presentation/components/BudgetItemListCard.tsx'), /BudgetItemIcon icon=\{item.icon\}/);
  assert.match(read('budgets/presentation/BudgetItemDetailView.tsx'), /BudgetItemIcon icon=\{item.icon\}/);
});
