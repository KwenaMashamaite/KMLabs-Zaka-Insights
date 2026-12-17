import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import test from 'node:test';
import { primaryPanelArtwork } from '../src/shared/components/primaryPanelArtwork.ts';
import { panelTabsVariant } from '../src/shared/components/panelTabsVariant.ts';

test('every primary panel group has artwork, including all three Budget Reports tabs', () => {
  const opts = {
    'Petrol card views': 'transactions vehicle statements usage',
    'Budget item sections': 'overview rules history', 'Budget workspace': 'budgets breakdown',
    'Document type': 'budgets payslips statements', 'Loans views': 'overview cards car',
    'Category view': 'bars pie transactions', 'Budget report view': 'snapshot analysis history',
    'Savings workspace': 'overview contributions goals breakdown',
    'Salary workspace': 'payslips history benefits', 'Transaction views': 'ledger transactions categories overrides transfers',
    'Category detail views': 'breakdown transactions', 'Transaction label source': 'custom supplied',
    'Grouping category views': 'setup transactions breakdown', 'Transfer rules': 'system personal',
    'Upload type': 'statements transactions payslips benefits',
  };
  const root = new URL('../src/features/', import.meta.url);
  const found = new Set();
  for (const f of readdirSync(root, { recursive: true }).filter((p) => p.endsWith('.tsx'))) {
    const src = readFileSync(new URL(f, root), 'utf8');
    for (const [, attrs] of src.matchAll(/<PanelTabs(?:<[^>]+>)?\s+([^<]*?)\/>/g)) {
      if (attrs.includes('level="nested"')) continue;
      const label = attrs.match(/label="([^"]+)"/)?.[1];
      if (label) { assert.ok(opts[label], f + ': ' + label); found.add(label); }
    }
  }
  for (const [group, values] of Object.entries(opts)) {
    assert.ok(found.has(group), group);
    for (const value of values.split(' ')) assert.ok(primaryPanelArtwork(group, value), group + ': ' + value);
  }
  assert.deepEqual(opts['Budget report view'].split(' ').map((value) => primaryPanelArtwork('Budget report view', value)), ['reports','chart','history']);
});

test('icon allowance changes the fixed threshold and large text preserves the secondary treatment', () => {
  const plain = [{ label: 'Reports' }, { label: 'History' }];
  const icons = plain.map((option) => ({ ...option, icon: 'reports' }));
  assert.equal(panelTabsVariant('primary', 210, 1, plain), 'fixed');
  assert.equal(panelTabsVariant('primary', 210, 1, icons), 'scrollable');
  assert.equal(panelTabsVariant('nested', 210, 2, icons), 'compact');
});

test('Settings sends artwork only to its primary row and Back goes after the heading', () => {
  const view = readFileSync(new URL('../src/features/settings/presentation/SettingsWorkspace.tsx', import.meta.url), 'utf8');
  const config = readFileSync(new URL('../src/features/settings/viewmodels/settingsPanels.ts', import.meta.url), 'utf8');
  assert.match(view, /afterHeading=\{!blocked && backTarget.kind !== 'workspace' \? <BackLink label="Back" onPress=\{goBack\}/);
  assert.match(view, /renderIcon: .*<AppArtwork name=\{item.icon\}/);
  assert.match(view, /level="nested" options=\{editors\}/);
  assert.equal((config.match(/^  \w+: \{ label: '[^']+', icon: /gm) ?? []).length, 7);
});
