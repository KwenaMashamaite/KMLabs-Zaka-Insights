import assert from 'node:assert/strict';
import test from 'node:test';
import { readFileSync } from 'node:fs';
import { budgetHealthChartRows } from '../src/features/reports/viewmodels/budgetHealthRows.ts';
import { historyInsight, historyRange, itemVarianceLabel, reportHistoryLabels, reportPeriodDates, reportPeriodIsCurrent,
  reportStatusLabel, reportUsage, reportVariance } from '../src/features/reports/viewmodels/reportPresentation.ts';

const period = (budgetId, month, start, end, target = 25000, spent = 23000) => ({
  budgetId, month, periodStartDate: start, periodEndDate: end, target, spent,
  variance: spent - target, usagePercent: target ? spent / target * 100 : 100, status: 'DoingOkay',
});
const a = period(1, '2026-11-01', '2026-10-25', '2026-11-24');
const b = period(2, '2026-11-01', '2026-11-01', '2026-11-30');
const c = period(3, '2026-12-01', '2026-11-25', '2026-12-24');

test('same-month budgets get distinct chronological graph slots and names', () => {
  const labels = reportHistoryLabels([c, b, a]);
  assert.deepEqual(labels.map(x => x.row.budgetId), [1, 2, 3]);
  assert.deepEqual(labels.map(x => x.short), ['Nov A', 'Nov B', 'Dec']);
  assert.equal(labels[1].full, 'November 2026 · B');
  assert.match(reportPeriodDates(a), /25 Oct.*24 Nov.*2026/);
});

test('range limits covered calendar months, not number of budgets', () => {
  assert.deepEqual(historyRange([c,b,a], 1), [c]);
  assert.deepEqual(historyRange([c,b,a], 2), [c,b,a]);
  assert.deepEqual(historyRange([c,b,a]), [c,b,a]);
});

test('history explanation uses real variance and actual boundary dates', () => {
  assert.equal(reportPeriodIsCurrent(c,'2026-12-24'), true);
  assert.equal(reportPeriodIsCurrent(c,'2026-12-25'), false);
  assert.match(historyInsight(c,'December 2026','2026-12-21'), /below target with 3 days left/);
  assert.match(historyInsight(c,'December 2026','2026-12-24'), /final day/);
  assert.doesNotMatch(historyInsight(c,'December 2026','2026-12-25'), /days left|final day/);
  assert.match(historyInsight({ ...c, variance: 50 }, 'December','2026-12-21'), /over target/);
});

test('variance and target semantics distinguish minimum shortfalls, zero and overspending', () => {
  assert.match(itemVarianceLabel({isMinimumAmount:true,variance:-10}), /short/);
  assert.match(itemVarianceLabel({isMinimumAmount:true,variance:10}), /above minimum/);
  assert.match(itemVarianceLabel({isMinimumAmount:false,variance:10}), /over/);
  assert.equal(reportUsage(0,100),'No target');
  assert.match(reportUsage(10,117.4), /117/);
  assert.equal(reportVariance(0), 'On target');
  assert.equal(reportStatusLabel('Overspending',false),'Overspent');
});

test('impact total can account for more than twelve visible rows', () => {
  const rows = Array.from({length: 15},(_,i)=>({name:String(i),status:'Overspending',variance:10}));
  assert.equal(budgetHealthChartRows(rows,'Overspending',v=>v).length,12);
  assert.equal(budgetHealthChartRows(rows,'Overspending',v=>v,Infinity).reduce((s,x)=>s+x.impact,0),150);
});

test('graph and detail card retain in-card disclosures, actual period identity and sheet action', () => {
  const graph = readFileSync(new URL('../src/features/reports/presentation/ReportHistoryGraph.tsx',import.meta.url),'utf8');
  const analysis = readFileSync(new URL('../src/features/reports/presentation/BudgetHealthAnalysis.tsx',import.meta.url),'utf8');
  assert.match(graph, /<ChartValuesDisclosure title="Period values"/);
  assert.match(graph, /strokeDasharray="6 4"/);
  assert.match(analysis, /<ChartValuesDisclosure title="Item values"/);
  assert.match(analysis, /subtitle=\{reportPeriodDates\(period\)\}/);
  assert.match(analysis, /label="Open budget item"/);
});
