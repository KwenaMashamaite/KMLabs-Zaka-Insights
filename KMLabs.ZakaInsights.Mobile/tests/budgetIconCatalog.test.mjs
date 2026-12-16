import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { runInNewContext } from 'node:vm';
import test from 'node:test';
import ts from 'typescript';

const source = (path) => readFileSync(new URL('../src/features/budgets/' + path, import.meta.url), 'utf8');
const catalog = source('viewmodels/budgetIconCatalog.ts');
const module = { exports: {} };
runInNewContext(ts.transpileModule(catalog, { compilerOptions: { module: ts.ModuleKind.CommonJS } }).outputText, {
  module, exports: module.exports, require: (path) => path,
});
const { budgetIconOptions, defaultBudgetIconKey, findBudgetIcon, resolveBudgetIcon, searchBudgetIcons } = module.exports;

test('all 64 distinct bundled WebP icons retain the established saved keys', () => {
  assert.equal(budgetIconOptions.length, 64);
  assert.equal(new Set(budgetIconOptions.map(({ key }) => key)).size, 64);
  for (const key of ['home', 'budget', 'groceries', 'transportation', 'entertainment', 'healthcare', 'savings', 'phone', 'family', 'shopping']) {
    assert.equal(findBudgetIcon(key)?.key, key);
  }
  const artwork = new Set();
  for (const { key, source } of budgetIconOptions) {
    assert.match(key, /^[a-z][a-z0-9-]{0,39}$/);
    assert.equal(source, '../../../../assets/budget-icons/' + key + '.webp');
    const buffer = readFileSync(new URL('../assets/budget-icons/' + key + '.webp', import.meta.url));
    assert.equal(buffer.toString('ascii', 0, 4), 'RIFF', key);
    assert.equal(buffer.toString('ascii', 8, 12), 'WEBP', key);
    artwork.add(createHash('sha256').update(buffer).digest('hex'));
  }
  assert.equal(artwork.size, 64);
});

test('search uses names, groups and familiar aliases, but never changes the selected key', () => {
  for (const [query, key] of [['petrol', 'fuel'], ['load-shedding', 'electricity'], ['fibre', 'internet'], ['CRÈCHE', 'childcare'], ['minibus taxi', 'public-transport'], ['home loan', 'mortgage'], ['entertainment', 'entertainment']]) {
    assert.ok(searchBudgetIcons(query).some((option) => option.key === key), query);
  }
  assert.equal(searchBudgetIcons('no-matching-icon').length, 0);
  assert.equal(searchBudgetIcons('').length, 64);
  assert.equal(defaultBudgetIconKey, 'budget');
  assert.equal(resolveBudgetIcon('GROCERIES').key, 'groceries');
  for (const [legacy, canonical] of [['restaurant', 'dining'], ['fast-food', 'takeaways'], ['wifi', 'internet'], ['bus', 'public-transport'], ['health', 'healthcare'], ['travel-stay', 'accommodation']]) {
    assert.equal(resolveBudgetIcon(legacy).key, canonical);
  }
  assert.equal(resolveBudgetIcon('legacy-custom-key').key, 'budget');
  assert.equal(resolveBudgetIcon(null).key, 'budget');
  assert.match(source('viewmodels/useBudgetItemFormViewModel.ts'), /useState\(initialItem\?\.icon \|\| defaultBudgetIconKey\)/);
  assert.match(source('presentation/components/BudgetIconPicker.tsx'), /useState\(selected\)/);
  assert.match(source('presentation/components/BudgetIconPicker.tsx'), /onSelect\(draft\)/);
});

test('create and edit preview the draft, and detail and list surfaces use the saved item artwork', () => {
  const form = source('presentation/BudgetItemFormView.tsx');
  const picker = source('presentation/components/BudgetIconPicker.tsx');
  assert.match(form, /BudgetIconPicker selected=\{model.icon\} onSelect=\{model.setIcon\}/);
  assert.match(form, /BudgetItemIcon icon=\{model.icon\}/);
  assert.match(picker, /accessibilityRole="radio" accessibilityLabel=\{label\}/);
  assert.match(picker, /SelectionMark selected=\{checked\}/);
  assert.doesNotMatch(form, /option\.glyph/);
  assert.match(source('presentation/components/BudgetItemListCard.tsx'), /BudgetItemIcon icon=\{item.icon\}/);
  assert.match(source('presentation/BudgetItemDetailView.tsx'), /BudgetItemIcon icon=\{item.icon\}/);
});
