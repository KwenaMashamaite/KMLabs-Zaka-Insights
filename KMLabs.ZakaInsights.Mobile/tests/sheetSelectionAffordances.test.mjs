import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';

const read = (path) => readFileSync(new URL('../src/features/' + path, import.meta.url), 'utf8');

test('provider and period sheet rows expose checked state without a drill-down arrow', () => {
  for (const [path, checked] of [
    ['uploads/presentation/components/UploadProviderSheet.tsx', 'selected'],
    ['budgets/presentation/components/BudgetPeriodSheet.tsx', 'active'],
  ]) {
    const source = read(path);
    assert.match(source, /accessibilityRole="radio"/);
    assert.ok(source.includes('checked: ' + checked));
    assert.ok(source.includes('<SelectionMark selected={' + checked + '} />'));
    assert.doesNotMatch(source, /chevron-right|chevronRight/);
  }
});

test('insights distinguishes selecting a view from opening more information', () => {
  const source = read('insights/presentation/InsightsOverviewView.tsx');
  assert.match(source, /<SelectablePanel label="Financial overview" description="Current view" selected/);
  assert.match(source, /<SheetAction [^\n]*label="Agent insights unavailable"[^\n]*setSheet\('agent'\)/);
});

test('the two fixed payslip bases are directly selectable without a dropdown', () => {
  const source = read('salary/presentation/SalaryPayslipDetailsView.tsx');
  assert.match(source, /<SegmentedTabs[^\n]*label="Breakdown basis"[^\n]*onChange=\{model.setBreakdownBasis\}/);
  assert.match(source, /value: 'ctc', label: 'Cost to company'/);
  assert.match(source, /value: 'gross', label: 'Gross pay'/);
  assert.doesNotMatch(source, /SelectField|SalaryChoiceSheet/);
});
