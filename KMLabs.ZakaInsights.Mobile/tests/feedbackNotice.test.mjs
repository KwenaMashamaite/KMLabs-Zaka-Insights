import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import test from 'node:test';
import vm from 'node:vm';
import { getAppColors } from '../src/theme/appTheme.ts';
import { feedbackPresentation } from '../src/shared/feedback/feedbackPresentation.ts';

function luminance(hex) {
  return hex.slice(1).match(/.{2}/g).map(part => parseInt(part, 16) / 255)
    .map(channel => channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4)
    .reduce((sum, channel, index) => sum + channel * [0.2126, 0.7152, 0.0722][index], 0);
}

function contrast(first, second) {
  const [light, dark] = [luminance(first), luminance(second)].sort((a, b) => b - a);
  return (light + 0.05) / (dark + 0.05);
}

const load = path => readFile(new URL('../src/' + path, import.meta.url), 'utf8');

for (const mode of ['light', 'dark']) {
  test(`notice tones remain legible and distinct in ${mode} theme`, () => {
    const colors = getAppColors(mode);
    assert.equal(new Set(Object.values(colors.feedback).map(value => value.surface)).size, 4);
    for (const [tone, { foreground, surface, border }] of Object.entries(colors.feedback)) {
      assert.notEqual(surface, colors.surface, tone);
      assert.ok(contrast(foreground, surface) >= 4.5, tone + ' copy and icon');
      assert.ok(contrast(border, surface) >= 3, tone + ' outline');
    }
  });
}

test('passive information never suggests refresh and each severity has its own icon', () => {
  assert.equal(feedbackPresentation.info.icon, 'info');
  assert.equal(feedbackPresentation.warning.icon, 'alert');
  assert.equal(feedbackPresentation.error.role, 'alert');
  assert.equal(new Set(Object.values(feedbackPresentation).map(value => value.icon)).size, 4);
});

test('notice copy is announced separately from its optional action and can wrap', async () => {
  const notice = await load('shared/feedback/FeedbackNotice.tsx');
  const library = dirname(createRequire(import.meta.url).resolve('kmlabs.components.reactnative'));
  const filename = join(library, 'shared/feedback/FeedbackLayout.js');
  const source = await readFile(filename, 'utf8');
  assert.match(notice, /<InlineFeedback[\s\S]*accessibilityRole=\{role\} accessibilityLiveRegion=\{liveRegion\}[\s\S]*onDismiss=\{onDismiss\}/);
  const createElement = (type, props) => ({ type, props });
  const dependencies = {
    'react/jsx-runtime': { jsx: createElement, jsxs: createElement },
    'react-native': { View: 'View', Text: 'Text', Pressable: 'Pressable', StyleSheet: { create: value => value } },
    '../../theme/AppThemeProvider': { useAppTheme: () => ({ colors: getAppColors('dark') }) },
    '../components/Controls': { Panel: 'Panel' },
  };
  const local = createRequire(filename);
  const exports = {};
  vm.runInNewContext(source, { exports, require: (name) => dependencies[name] ?? local(name) });
  const onDismiss = () => {};
  const dismissLabel = 'Dismiss failure';
  const action = createElement('Button', { children: 'Retry' });
  const layout = exports.InlineFeedback({
    title: 'Failure', message: 'This explanation may wrap.', tint: getAppColors('dark').feedback.error,
    accessibilityRole: 'alert', accessibilityLiveRegion: 'polite', presentation: 'accent', action, onDismiss, dismissLabel,
  });
  const [, copy, dismiss] = layout.props.children;
  const [announcement, retry] = copy.props.children;
  assert.equal(announcement.props.accessibilityRole, 'alert');
  assert.equal(announcement.props.accessibilityLiveRegion, 'polite');
  assert.equal(retry, action);
  assert.equal(copy.props.style.minWidth, 0);
  assert.equal(announcement.props.children[1].props.numberOfLines, undefined);
  assert.equal(dismiss.type, 'Pressable');
  assert.equal(dismiss.props.accessibilityLabel, dismissLabel);
  assert.equal(dismiss.props.onPress, onDismiss);
  assert.equal(dismiss.props.style.minHeight, 44);
  assert.equal(dismiss.props.style.minWidth, 44);
});

test('loan overview keeps its empty, error, and unavailable states without the redundant notice', async () => {
  const overview = await load('features/loans/presentation/LoansView.tsx');
  assert.doesNotMatch(overview, /Based on supported imported statements|Only supported loan categories are included/);
  assert.match(overview, /empty=\{state\.data\?\.categories\.length === 0\}/);
  assert.match(overview, /emptyActionLabel="Go to Uploads"/);
  assert.match(overview, /failureTitle="Couldn’t load your overview"/);
  assert.match(overview, /<FeedbackNotice title="Car finance isn’t available"/);
  const credit = await load('features/loans/presentation/LoanCreditCardsView.tsx');
  assert.match(credit, /<CreditCardFacts card=\{card\} \/>\s*<FeedbackNotice title="From your most recent imported statement" tone="info" compact/);
});

test('budget confirmation explains finalisation without repeating the warning as a status notice', async () => {
  const overview = await load('features/budgets/presentation/BudgetsOverviewView.tsx');
  assert.doesNotMatch(overview, /<FeedbackNotice title="Budget finalized"/);
  assert.match(overview, /copy="Once finalized, budget items cannot be added, changed, or removed\."/);
  const period = await load('features/budgets/presentation/BudgetPeriodFormView.tsx');
  assert.doesNotMatch(period, /title="Budget period committed"/);
  assert.match(period, /title="This period can’t be changed once saved"/);
  const confirmation = await load('shared/components/ConfirmationSheet.tsx');
  assert.match(confirmation, /dismissible=\{!busy\}/);
  assert.match(confirmation, /purposeTone=\{danger \? 'warning' : 'info'\}/);
  assert.match(confirmation, /onClose=\{onCancel\}/);
  assert.match(confirmation, /onConfirm=\{onConfirm\}/);
});
