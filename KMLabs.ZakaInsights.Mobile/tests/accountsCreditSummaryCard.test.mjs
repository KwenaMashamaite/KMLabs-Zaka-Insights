import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import { latestCombinedCreditSnapshot } from '../src/features/accounts/viewmodels/creditUtilization.ts';

import { creditDateLabel } from '../src/features/accounts/viewmodels/creditPeriods.ts';

const jsx = (type, props) => ({ type, props });
const collect = (node, type) => Array.isArray(node) ? node.flatMap((item) => collect(item, type))
  : !node || typeof node !== 'object' ? []
    : [...(node.type === type ? [node.props] : []), ...collect(node.props.children, type)];
const path = new URL('../src/features/accounts/presentation/AccountsCreditSummaryCard.tsx', import.meta.url);
const js = ts.transpileModule(readFileSync(path, 'utf8'), {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;

function load(mode) {
  const colors = getAppColors(mode);
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { Text: 'Text', View: 'View', StyleSheet: { create: (styles) => styles } },
    AppThemeProvider: { useAppTheme: () => ({ colors }) },
    layoutTokens: { radius: {}, spacing: {}, typography: {} },
    creditPeriods: { creditDateLabel },
  };
  const output = {};
  new Function('require', 'exports', js)((specifier) => {
    const key = specifier.split('/').at(-1);
    return modules[specifier] ?? modules[key] ?? { [key]: key };
  }, output);
  return output.AccountsCreditSummaryCard;
}

for (const mode of ['light', 'dark']) {
  test(`${mode}: credit landing summary presents real figures, caps the bar and opens combined details`, () => {
    const Card = load(mode);
    let opened = 0;
    const snapshot = latestCombinedCreditSnapshot({ points: [{ date: '2026-05-01', utilizedAmount: 150, creditLimit: 120 }] });
    const card = Card({ snapshot, loading: false, onOpen: () => opened++ });
    assert.equal(card.type, 'Panel');
    card.props.onPress();
    assert.equal(opened, 1);
    const displayed = collect(card, 'Text').map(({ children }) => [children].flat().join('')).join(' ');
    assert.match(displayed, /125\s*%/);
    assert.match(displayed, /used of/);
    assert.match(displayed, /May 2026/);
    assert.ok(collect(card, 'View').some(({ style }) => [style].flat().some((item) => item?.width === '100%')));
    for (const loading of [true, false]) {
      const unavailable = Card({ snapshot: undefined, loading, onOpen() {} });
      assert.deepEqual(collect(unavailable, 'Text').map(({ children }) => children),
        ['Combined credit utilisation', loading ? 'Loading credit utilisation' : 'No current utilisation available']);
    }
  });
}
