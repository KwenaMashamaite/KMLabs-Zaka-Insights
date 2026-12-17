import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import test from 'node:test';
import ts from 'typescript';

const src = fileURLToPath(new URL('../src/features/settings/', import.meta.url));
const cache = new Map();
function load(file) {
  const full = resolve(src, file);
  if (cache.has(full)) return cache.get(full);
  const module = { exports: {} };
  cache.set(full, module.exports);
  const output = ts.transpileModule(readFileSync(full, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS },
  }).outputText;
  new Function('module', 'exports', 'require', output)(module, module.exports, (specifier) => {
    assert.ok(specifier.startsWith('.'), specifier);
    return load(resolve(dirname(full), specifier + '.ts'));
  });
  return module.exports;
}

const { preferenceInformation } = load('presentation/FieldInformation.ts');
const { settingHelp, settingsHelp } = load('presentation/SettingsInformation.ts');
const { settingsEditors } = load('viewmodels/settingsEditors.ts');

test('lists use one bullet per explicit point rather than dividing prose by punctuation', () => {
  const points = ['Use e.g. a portable device.', 'Confirm your choice before saving.'];
  assert.deepEqual(settingHelp('Example', 'Intro', points).blocks[0].bullets, points);
  assert.equal(settingHelp('Example', 'Intro').blocks, undefined);
  assert.equal(settingsHelp.access.blocks[0].bullets.length, 2);
});

test('all actual configurable settings have type-specific help', () => {
  for (const definition of Object.values(settingsEditors)) {
    for (const field of definition.fields) {
      const doc = preferenceInformation(definition.path, field);
      assert.ok(doc?.introduction, definition.path + ':' + field.key);
      if (field.readOnly) assert.equal(doc.blocks[0].title, 'Availability', field.key);
      else if (field.kind === 'boolean') assert.deepEqual(doc.blocks.slice(0, 2).map(({ title }) => title),
        ['When this setting is on', 'When this setting is off'], field.key);
      else if (field.kind === 'choice' && field.key !== 'dayOfMonth') {
        assert.deepEqual(doc.blocks.filter(({ type }) => type === 'section').map(({ title }) => title),
          field.choices.map(({ label }) => label), field.key);
        assert.ok(doc.blocks.filter(({ type }) => type === 'section').every(({ paragraphs }) => paragraphs?.[0]), field.key);
      }
    }
  }
  const advanced = load('viewmodels/reportPreferences.ts').reportSectionPreferences(true);
  assert.equal(preferenceInformation(advanced.path, advanced.fields.at(-1)).blocks[0].title, 'When this setting is on');
});

test('transfer toggles explain the actual scope, criteria, effects, and original records', () => {
  const fields = settingsEditors.transactions.fields;
  const internal = preferenceInformation('financial', fields.find(f => f.key === 'internalTransferMatchingEnabled'));
  const cross = preferenceInformation('financial', fields.find(f => f.key === 'crossBankTransferMatchingEnabled'));
  assert.match(internal.introduction, /same bank/);
  assert.match(internal.blocks[0].paragraphs[0], /same amount on the same day/);
  assert.match(cross.blocks[0].paragraphs[0], /Capitec to Discovery Bank.*same amount within seven days/);
  for (const doc of [internal, cross]) {
    assert.match(doc.blocks[1].paragraphs[0], /Built-in.*stops/);
    assert.match(doc.blocks[2].paragraphs[0], /R500.*excluded from income and spending totals/);
    assert.equal(doc.blocks[3].type, 'note');
    assert.match(doc.blocks[3].text, /own transfer rules still apply/);
    assert.doesNotMatch(JSON.stringify(doc), /eligible transfers/);
  }
});

test('dynamic choices explain only available strategies and dates are not 31 repeated bullets', () => {
  const doc = preferenceInformation('ai/context', {
    key: 'selectedStrategyKey', label: 'Context strategy', kind: 'choice',
    choices: [{ value: 'sliding-window', label: 'Recent-message window' }],
  });
  assert.deepEqual(doc.blocks.filter(({ type }) => type === 'section').map(({ title }) => title), ['Recent-message window']);
  assert.match(doc.blocks[0].paragraphs[0], /newest complete exchanges/);
  const date = settingsEditors.budgetDelivery.fields.find(f => f.key === 'dayOfMonth');
  const help = preferenceInformation('budget-document-delivery', date);
  assert.equal(help.blocks.length, 1);
  assert.match(help.blocks[0].text, /last day/);
});

test('bespoke controls use options, scope and access notes rather than repeat the row label', () => {
  assert.deepEqual(settingsHelp.appearance.blocks.map(({ title }) => title), ['System', 'Light', 'Dark']);
  assert.match(settingsHelp.timeout.blocks[1].text, /inactivity/);
  assert.equal(settingsHelp.security.blocks[1].type, 'note');
  assert.deepEqual(settingsHelp.tokenPermissions.blocks.map(({ title }) => title), ['Read', 'Write', 'Limit access']);
  assert.match(settingsHelp.permissions.blocks.at(-1).text, /account.*approvals/);
});
