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
  const sprites = customCategoryIcons.flatMap((icon) => icon.sprite ? [icon.sprite] : []);
  assert.equal(sprites.length, 16);
  assert.equal(new Set(sprites.map(({ row, column }) => row + ':' + column)).size, 16);
  assert.ok(sprites.every(({ row, column }) => row >= 0 && column >= 0 && row < columns && column < columns));
  assert.ok(search('car  vâlet').some(({ key }) => key === 'custom-car-wash'));
  assert.ok(search('wi-fi').some(({ key }) => key === 'custom-broadband'));
  assert.ok(search('Craft BEER').some(({ key }) => key === 'custom-beer'));
});
