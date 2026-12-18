import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import * as salary from '../src/features/salary/viewmodels/salaryPayslipDetails.ts';
import { formatCurrency } from '../src/features/salary/viewmodels/salaryPayslipList.ts';
import { getAppColors } from '../src/theme/appTheme.ts';

const slip = {
  provider: 'Payroll Co', nettPay: 2400, grossPay: 3000, totalDeductions: 600, costToCompany: 3300,
  costToCompanyItems: [{ id: 1, name: 'Provident fund', amount: 300 }],
  earnings: [{ id: 2, name: 'Basic salary', amount: 3000 }], deductions: [{ id: 3, name: 'Other deduction', amount: 600 }],
};
const jsx = (type, props) => typeof type === 'function' ? type(props) : { type, props };
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node || typeof node !== 'object' ? []
    : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
const textOf = (node) => find(node, 'Text').map(({ children }) => Array.isArray(children) ? children.join('') : children);

function load(file, mode, imports = {}, width = 350, fontScale = 1) {
  const source = readFileSync(new URL('../src/features/salary/presentation/components/' + file + '.tsx', import.meta.url), 'utf8');
  const js = ts.transpileModule(source, { compilerOptions: {
    module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
  } }).outputText;
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx, Fragment: 'Fragment' },
    react: { useState: () => [width, () => {}] },
    'react-native': { View: 'View', Text: 'Text', Image: 'Image', useWindowDimensions: () => ({ fontScale }),
      StyleSheet: { create: (style) => style, hairlineWidth: 1 } },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode) }) },
    layoutTokens: { radius: {}, spacing: { xs: 4, sm: 8, md: 12 }, typography: {} },
    AppArtwork: { AppArtwork: 'Artwork' }, Panel: { Panel: 'Panel' },
    FeedbackNotice: { FeedbackNotice: 'Notice' }, salaryPayslipDetails: salary,
    salaryPayslipList: { formatCurrency }, ...imports,
  };
  const exports = {};
  new Function('require', 'exports', js)((name) => name.endsWith('.webp') ? name : modules[name] ?? modules[name.split('/').at(-1)], exports);
  return exports;
}

for (const mode of ['light', 'dark']) {
  test(`${mode} payslip summary groups real amounts, identifies the provider, and preserves a bonus when present`, () => {
    const { SalaryPayslipSummary } = load('SalaryPayslipSummary', mode);
    const tree = SalaryPayslipSummary({ paySlip: slip });
    assert.deepEqual(textOf(tree), ['Take-home pay', formatCurrency(2400), 'Payroll Co payslip',
      'Cost to company', formatCurrency(3300), 'Gross pay', formatCurrency(3000), 'Total deductions', formatCurrency(600)]);
    assert.equal(find(tree, 'Artwork')[0].name, 'salary');
    assert.equal(find(tree, 'Text')[0].style[1].color, getAppColors(mode).informationText);
    assert.ok(find(tree, 'View').some(({ style }) => style?.[1]?.flexDirection === 'row' && style[1].paddingTop));
    const narrow = load('SalaryPayslipSummary', mode, {}, 245, 1.5).SalaryPayslipSummary({ paySlip: {
      ...slip, earnings: [{ name: 'Bonus', amount: 100 }],
    } });
    assert.ok(!find(narrow, 'View').some(({ style }) => style?.[1]?.flexDirection === 'row' && style[1].paddingTop));
    assert.deepEqual(textOf(narrow).slice(-2), ['Bonus', formatCurrency(100)]);
  });

  test(`${mode} line items show matching illustrations or a generic fallback without changing imported values`, () => {
    const row = load('SalaryLineItemRow', mode);
    const { SalaryLineItemTable } = load('SalaryLineItemTable', mode, { SalaryLineItemRow: row });
    const tree = SalaryLineItemTable({ title: 'Cost to company', items: [...slip.costToCompanyItems, {
      id: 2, name: 'Other line', amount: -5, description: 'Additional detail',
    }] });
    assert.deepEqual(textOf(tree), ['Cost to company', 'Provident fund', formatCurrency(300),
      'Other line', 'Additional detail', formatCurrency(-5)]);
    assert.match(find(tree, 'Image')[0].source, /retirement\.webp$/);
    assert.equal(find(tree, 'Artwork')[0].name, 'receipt');
    assert.ok(find(tree, 'View').some(({ style }) => style?.[1]?.borderTopWidth));
    assert.equal(find(SalaryLineItemTable({ title: 'Deductions', items: [] }), 'Notice').length, 1);
  });

  test(`${mode} breakdown displays primary amounts first and matches each segment to its textual legend`, () => {
    const row = load('SalaryLineItemRow', mode);
    const { SalaryBreakdown } = load('SalaryBreakdown', mode, { SalaryLineItemRow: row });
    for (const [basis, first, second, secondColor] of [
      ['ctc', 'Salary package', 'Employer contributions', getAppColors(mode).feedback.success.border],
      ['gross', 'Take-home pay', 'Total deductions', getAppColors(mode).feedback.error.border],
    ]) {
      const tree = SalaryBreakdown({ basis, paySlip: slip });
      const rows = textOf(tree);
      assert.deepEqual([rows[0], rows[3]], [first, second]);
      assert.match(rows[1], /% of (CTC|gross pay)$/);
      assert.match(rows[4], /% of (CTC|gross pay)$/);
      const segments = find(tree, 'View').filter(({ style }) => typeof style?.flex === 'number' && style.backgroundColor);
      assert.deepEqual(segments.map(({ style }) => style.backgroundColor), [getAppColors(mode).informationText, secondColor]);
      assert.ok(Math.abs(segments.reduce((sum, { style }) => sum + style.flex, 0) - 1) < 1e-8);
    }
  });
}

test('breakdown does not invent the missing difference or a percent for a zero reported total', () => {
  const mismatch = salary.presentPayslipBreakdown({ ...slip, grossPay: 3250 }, 'gross');
  assert.ok(mismatch.mismatched);
  assert.equal(mismatch.entries[0].barShare, 2400 / 3000);
  assert.equal(mismatch.entries[0].totalShare, 2400 / 3250);
  assert.equal(salary.presentPayslipBreakdown({ ...slip, grossPay: 0 }, 'gross').entries[0].totalShare, null);
  assert.deepEqual(salary.presentPayslipBreakdown({ ...slip, totalDeductions: 0, nettPay: 0 }, 'gross').entries, []);
});
