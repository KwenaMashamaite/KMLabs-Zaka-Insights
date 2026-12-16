import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { panelTabsVariant } from '../src/shared/components/panelTabsVariant.ts';

const workspace = [{ label: 'Ledger' }, { label: 'Categories' }, { label: 'Overrides' }];
const categories = [{ label: 'Derived' }, { label: 'Managed' }];

test('primary tabs switch to the scrolling control on narrow screens and at larger text sizes', () => {
  assert.equal(panelTabsVariant('primary', 450, 1, workspace), 'fixed');
  assert.equal(panelTabsVariant('primary', 280, 1, workspace), 'scrollable');
  assert.equal(panelTabsVariant('primary', 450, 1.5, workspace), 'scrollable');
  assert.equal(panelTabsVariant('primary', 170, 1, [{ label: 'A' }, { label: 'An unusually long section label' }]), 'scrollable');
});

test('nested tabs use the compact scrolling treatment even when they fit', () => {
  assert.equal(panelTabsVariant('nested', 800, 1, categories), 'compact');
  assert.equal(panelTabsVariant('nested', 250, 2, categories), 'compact');
});

test('Categories selects the shared primary and nested navigation treatments', () => {
  for (const name of ['DerivedCategoriesView', 'TransactionCategoriesView']) {
    const source = readFileSync(new URL(`../src/features/transactions/presentation/screens/${name}.tsx`, import.meta.url), 'utf8');
    assert.match(source, /<PanelTabs label="Transaction views"/);
    assert.match(source, /<PanelTabs level="nested" label="Category views"/);
    assert.doesNotMatch(source, /<SegmentedTabs/);
  }
});
