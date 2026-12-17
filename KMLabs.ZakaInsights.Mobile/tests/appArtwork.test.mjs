import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
const read = (path) => readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');

test('Mobile app-wide 3D artwork bundles approved feature art and new transparent WebPs', () => {
  const source = read('shared/components/AppArtwork.tsx');
  const entries = [...source.matchAll(/(\w+): require\('\.\.\/\.\.\/\.\.\/(assets\/[^']+)'\)/g)];
  assert.equal(entries.filter((m) => m[2].startsWith('assets/feature-icons/')).length, 17);
  for (const [, key, path] of entries) {
    const file = readFileSync(new URL('../' + path, import.meta.url));
    assert.equal(file.subarray(8, 12).toString(), 'WEBP', key);
    assert.ok(file.length < 40_000, key);
  }
  assert.match(source, /accessible=\{false\}/);
});

test('navigation, More, Home shortcuts and feature icons all use the same artwork', () => {
  assert.match(read('shared/components/BottomTabIcon.tsx'), /<AppArtwork name=\{name\}/);
  assert.match(read('features/more/presentation/components/MoreMenuIcon.tsx'), /<AppArtwork name=\{option\}/);
  assert.match(read('features/home/presentation/HomeQuickActions.tsx'), /<AppArtwork name=\{artworkByAction\[action.id\]\}/);
  const control = read('shared/components/ControlIcon.tsx');
  assert.match(control, /if \(illustration\) return <AppArtwork/);
  assert.match(control, /<Icon name=\{aliases\[name\]\}/);
  const map = control.split('const illustrations:')[1].split('export function')[0];
  assert.doesNotMatch(map, /\b(?:check|close|chevron|arrow-up|plus|stop)\b\s*:/);
});

test('the ledger Sort button keeps its label and sheet entry point and uses distinct decorative artwork', () => {
  const ledger = read('features/transactions/presentation/screens/TransactionsLedgerView.tsx');
  assert.match(ledger, /label="Filters" icon="filter"[\s\S]*label="Sort" icon="sort" variant="secondary" disabled=\{!viewModel.state.data\} onPress=\{\(\) => setSortOpen\(true\)\}[\s\S]*label="Summary" icon="chart"/);
  assert.match(ledger, /\{sortOpen \? <TransactionSortSheet/);
  assert.match(read('shared/components/ControlIcon.tsx'), /sort: 'sort'/);
  const asset = readFileSync(new URL('../assets/feature-icons/sort.webp', import.meta.url));
  for (const neighbour of ['filter', 'chart']) {
    assert.notDeepEqual(asset, readFileSync(new URL('../assets/feature-icons/' + neighbour + '.webp', import.meta.url)));
  }
});
