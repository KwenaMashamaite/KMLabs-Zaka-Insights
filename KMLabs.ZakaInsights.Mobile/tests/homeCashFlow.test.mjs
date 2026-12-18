import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const js = ts.transpileModule(readFileSync(new URL(
  '../src/features/home/presentation/HomeFinancialPanels.tsx', import.meta.url), 'utf8'), {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;
const jsx = (type, props) => ({ type, props });
const colors = { text: 'text', muted: 'muted', softBorder: 'divider',
  feedback: { error: { foreground: 'red', surface: 'redSurface' }, success: { foreground: 'green', surface: 'greenSurface' } } };
const sample = { period: { fromDate: '2026-11-01', toDate: '2026-11-02', completeCount: 2, accountCount: 10 },
  net: -1856.1, moneyIn: 0, moneyOut: 1852.1, partial: true };

function render(data, width = 410, fontScale = 1) {
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    'react-native': { StyleSheet: { create: (styles) => styles, hairlineWidth: 1 },
      useWindowDimensions: () => ({ width, fontScale }), Text: 'Text', View: 'View' },
    '../../../shared/feedback/ErrorNotice': { ErrorNotice: 'Notice' },
    '../../../shared/feedback/ErrorState': { ErrorState: 'Error' },
    '../../../shared/feedback/LoadingSkeleton': { LoadingSkeleton: 'Skeleton' },
    '../../../shared/components/BankProviderIcon': { BankProviderIcon: 'ProviderIcon' },
    '../../../shared/components/bankProviderPresentation': {},
    '../../../shared/components/ControlIcon': { ControlIcon: 'Icon' },
    '../../../shared/components/Panel': { Panel: 'Panel' },
    '../../../theme/AppThemeProvider': { useAppTheme: () => ({ colors }) },
    '../../../theme/layoutTokens': { radius: {}, spacing: {}, typography: {} },
    '../../transactions/viewmodels/transactionFormatting': { formatMoney: (amount) => amount === null ? 'Unavailable' : String(amount) },
    './HomeAccountBalanceCard': {},
    './homeEmptyPanels': { homeEmptyPanels: { cashFlow: { title: 'No cash flow data yet' } } },
  };
  const module = { exports: {} };
  new Function('require', 'module', 'exports', js)((name) => {
    assert.ok(name in modules, name);
    return modules[name];
  }, module, module.exports);
  return module.exports.HomeCashFlowPanel({ state: { data, activity: 'idle' }, onRetry() {} });
}

function* walk(node) {
  if (Array.isArray(node)) {
    for (const child of node) yield* walk(child);
  } else if (node && typeof node === 'object') {
    if (typeof node.type === 'function') yield* walk(node.type(node.props));
    else {
      yield node;
      yield* walk(node.props?.children);
    }
  }
}
const pick = (root, name) => [...walk(root)].filter((node) => node.type === name);
const copy = (root) => pick(root, 'Text').map((node) => node.props.children);
const amountColor = (root, amount) => pick(root, 'Text').find((x) => x.props.children === amount).props.style.at(-1).color;

test('Cash flow leads with signed net, followed by two neutral amounts and directional artwork', () => {
  const root = render(sample);
  assert.deepEqual(copy(root), ['Cash flow', '01 – 02 Nov 2026', 'Net movement', '-1856.1',
    'Money in', '0', 'Money out', '1852.1', 'Full-period coverage confirmed for 2 of 10 accounts.']);
  assert.equal(amountColor(root, '-1856.1'), 'red');
  assert.equal(amountColor(root, '1852.1'), 'text');
  assert.deepEqual(pick(root, 'Icon').map((x) => [x.props.name, x.props.color]), [['arrow-up', 'green'], ['arrow-up', 'red']]);
});

test('cross-month dates, missing values, stacked metrics and empty periods retain context', () => {
  const root = render({ ...sample, period: { ...sample.period, fromDate: '2026-10-31' }, moneyOut: null, net: 40 }, 350, 1.4);
  assert.ok(copy(root).includes('31 Oct 2026 – 02 Nov 2026'));
  assert.ok(copy(root).includes('Some totals were not reported.'));
  assert.equal(amountColor(root, '40'), 'green');
  assert.ok(pick(root, 'View').some((x) => Array.isArray(x.props.style) && x.props.style.some((y) => y?.width === '100%')));
  assert.deepEqual(copy(render({ ...sample, period: null })), ['Cash flow', 'No cash flow data yet', undefined]);
});
