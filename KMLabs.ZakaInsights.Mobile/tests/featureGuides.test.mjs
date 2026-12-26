import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import './support/typescript.mjs';

const { featureGuides, guideGroups, searchFeatureGuides } = await import('../src/features/about/viewmodels/featureGuides.ts');
import { uploadProviders, uploadTypeDetails } from '../src/features/uploads/models/uploadOptions.ts';
import { morePreferencesOptions, moreWorkspaceOptions } from '../src/features/more/models/moreMenuOptions.ts';

const source = async (path) => readFile(new URL('../src/' + path, import.meta.url), 'utf8');

test('every live workspace is documented once, including nested Benefits and all primary tabs', () => {
  const listed = guideGroups.flatMap(({ ids }) => [...ids]);
  const workspaces = [...moreWorkspaceOptions, ...morePreferencesOptions]
    .filter(({ id, kind }) => kind === 'destination' && id !== 'about')
    .map(({ id }) => id);
  const expected = [...workspaces, 'home', 'chat', 'transactions', 'budgets', 'benefits'];
  assert.deepEqual([...listed].sort(), expected.sort());
  assert.equal(new Set(listed).size, listed.length);
  for (const id of listed) {
    const guide = featureGuides[id];
    assert.ok(guide.location.includes('→'), id);
    assert.ok(guide.sections.length >= 2, id);
    assert.ok(guide.sections.every(([title, content]) => title.length && content.length), id);
  }
  assert.match(featureGuides.loans.sections[2][1], /Import a supported car finance statement/);
  assert.match(featureGuides.loans.sections[2][1], /outstanding capital/);
});

test('supported import formats and providers follow the actual Mobile import options', () => {
  for (const [mode, providers] of Object.entries(uploadProviders)) {
    const row = featureGuides.uploads.sections.find(([title]) => title === uploadTypeDetails[mode].format);
    assert.ok(row, mode);
    if (mode === 'carFinance') assert.equal(row[2], 'loan');
    for (const { name } of providers) assert.ok(row[1].includes(name), name);
  }
});

test('search looks inside sub-capabilities and locations; whitespace and case do not hide topics', () => {
  assert.deepEqual(searchFeatureGuides('  '), guideGroups.flatMap(({ ids }) => [...ids]));
  for (const [query, id] of [[' PDF   Sage ', 'uploads'], ['credit utilisation', 'accounts'], ['public web search', 'chat'],
    ['auto commit', 'savings'], ['Petrol card', 'benefits'], ['forgot password', 'profile'], ['document password', 'documents']]) {
    assert.ok(searchFeatureGuides(query).includes(id), query);
  }
  assert.deepEqual(searchFeatureGuides('zz-no-such-workflow'), []);
});

test('About is the single help UI, and each guide opens a registered workspace', async () => {
  const about = await source('features/about/presentation/AboutView.tsx');
  const guide = await source('features/about/presentation/FeatureGuidesView.tsx');
  const navigator = await source('features/more/presentation/MoreNavigator.tsx');
  assert.match(about, /SearchField/);
  assert.match(about, /Installed version/);
  assert.match(about, /Installed build/);
  assert.match(guide, /accessibilityState=\{\{ expanded \}\}/);
  assert.match(guide, /guideArtwork\[id\]/);
  assert.doesNotMatch(about, /navigate|onHowItWorks|onFeatureGuides/);
  assert.doesNotMatch(navigator, /navigate\('(FeatureGuide[s]?|HowItWorks)'/);
  assert.match(navigator, /benefits: \(\) => navigation\.navigate\('Salary', \{ screen: 'Benefits', initial: false \}\)/);
  for (const id of Object.keys(featureGuides)) assert.match(navigator, new RegExp('\\b' + id + ': \\(\\) => .*navigate'), id);
});

test('each capability has distinct bundled 3D artwork, reusing the current Savings jar', async () => {
  const artwork = await source('features/about/presentation/guideArtwork.ts');
  const entries = Array.from(artwork.split('export const detailArtwork')[0].matchAll(/(\w+): require\('\.\.\/\.\.\/\.\.\/\.\.\/(assets\/[^']+)'\)/g));
  assert.deepEqual(entries.map((match) => match[1]).sort(), Object.keys(featureGuides).sort());
  assert.equal(new Set(entries.map((match) => match[2])).size, entries.length);
  assert.match(artwork, /savings: require\('[^']*intro-budget-jar\.webp'\)/);
  for (const [, id, file] of artwork.matchAll(/(\w+): require\('\.\.\/\.\.\/\.\.\/\.\.\/(assets\/[^']+)'\)/g)) {
    const image = await readFile(new URL('../' + file, import.meta.url));
    assert.equal(image.subarray(8, 12).toString(), 'WEBP', id);
    assert.ok(image.length < 40_000, id);
  }
});

test('specialised subsections distinguish file support, step-by-step budgeting and chat approvals', async () => {
  const view = await source('features/about/presentation/FeatureGuidesView.tsx');
  assert.match(view, /Supported files and providers/);
  assert.match(view, /numbered\.includes\(id\) \? index \+ 1/);
  assert.match(view, /id === 'chat' && index === 2/);
  assert.match(featureGuides.chat.sections[2][0], /Review proposed changes/);
  assert.match(featureGuides.chat.sections[2][1], /Consequential actions still require a decision/);
});

test('feature details use meaning-specific artwork, including a separate credit-card detail', async () => {
  const artwork = await source('features/about/presentation/guideArtwork.ts');
  const keys = new Set([...artwork.split('export const detailArtwork')[1].matchAll(/^  (\w+): /gm)].map((m) => m[1]));
  for (const [id, guide] of Object.entries(featureGuides)) {
    for (const [heading, , image] of guide.sections) assert.ok(keys.has(image), id + ': ' + heading);
  }
  assert.deepEqual(featureGuides.loans.sections.slice(0, 2).map(([heading, , art]) => [heading, art]), [
    ['Imported loan balances', 'loan'], ['Credit cards', 'creditCard'],
  ]);
  assert.equal(featureGuides.salary.sections[0][2], 'payslip');
  assert.equal(featureGuides.transactions.sections[2][2], 'transfer');
  assert.deepEqual(featureGuides.settings.sections.map(([, , art]) => art), ['appearance', 'email', 'history', 'shield', 'chat']);
  assert.deepEqual(featureGuides.chat.sections.slice(1).map(([, , art]) => art), ['shield', 'approval', 'history', 'globe']);
});
