import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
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
  assert.match(notice, /<View accessibilityLiveRegion=\{liveRegion\} accessibilityRole=\{role\}[^>]*>[\s\S]*?<\/View>\s*\{actionLabel && onAction/);
  assert.match(notice, /copyGroup: \{ flex: 1, minWidth: 0/);
  assert.doesNotMatch(notice, /numberOfLines/);
  assert.equal((notice.match(/<Pressable\b/g) ?? []).length, 1);
  assert.match(notice, /\{onDismiss \? \(\s*<Pressable accessibilityRole="button"[^>]*onPress=\{onDismiss\}/);
  assert.match(notice, /dismiss: \{[^}]*minHeight: 44, minWidth: 44/);
});

test('loan overview scopes empty and populated data, with the qualification next to totals', async () => {
  const overview = await load('features/loans/presentation/LoansView.tsx');
  assert.match(overview, /Only supported loan categories are included\./);
  assert.match(overview, /Total debt[\s\S]*?\{coverage\}[\s\S]*?Debt breakdown/);
  assert.match(overview, /tab === 'overview' && state\.data\?\.categories\.length === 0 \? coverage/);
  const credit = await load('features/loans/presentation/LoanCreditCardsView.tsx');
  assert.match(credit, /<Fact label="Data through" value=\{date\.format\(new Date\(card\.dataThrough\)\)\} \/>\s*<FeedbackNotice title="From your most recent imported statement" tone="info" compact/);
});

test('finalized budget restrictions and dialogs use shared notices without changing confirmation behavior', async () => {
  const budget = await load('features/budgets/presentation/BudgetItemDetailView.tsx');
  assert.match(budget, /<FeedbackNotice title="Finalized budget" message="Budget item changes are unavailable\." tone="info" compact/);
  const confirmation = await load('shared/components/ConfirmationSheet.tsx');
  assert.match(confirmation, /dismissible=\{!busy\}/);
  assert.match(confirmation, /purposeTone=\{danger \? 'warning' : 'info'\}/);
  assert.match(confirmation, /onCancel=\{onCancel\}[\s\S]*onConfirm=\{onConfirm\}/);
});
