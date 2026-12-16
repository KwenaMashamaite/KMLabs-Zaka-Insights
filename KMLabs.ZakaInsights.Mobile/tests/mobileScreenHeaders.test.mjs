import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { readdirSync, readFileSync } from 'node:fs';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import ts from 'typescript';

const src = new URL('../src/', import.meta.url);
const read = (path) => readFileSync(new URL(path, src), 'utf8');
const files = readdirSync(fileURLToPath(src), { recursive: true }).filter((path) => path.endsWith('.tsx')).map((path) => path.split('\\').join('/'));

function markup(path) {
  const source = ts.createSourceFile(path, read(path), ts.ScriptTarget.Latest, true, ts.ScriptKind.TSX);
  const tags = [];
  const visit = (node) => {
    if (ts.isJsxSelfClosingElement(node) || ts.isJsxOpeningElement(node)) {
      tags.push({
        tag: node.tagName.getText(source),
        attributes: node.attributes.properties.filter(ts.isJsxAttribute),
        line: source.getLineAndCharacterOfPosition(node.getStart(source)).line + 1,
      });
    }
    ts.forEachChild(node, visit);
  };
  visit(source);
  return tags;
}

test('full-screen wrappers identify a header and ordinary headers provide exactly one purpose description', () => {
  const calls = [];
  for (const path of files) {
    for (const { tag, attributes, line } of markup(path)) {
      const props = new Map(attributes.map((attribute) => [attribute.name.getText(), attribute.initializer]));
      if (tag === 'Screen') assert.ok(props.has('header'), path + ':' + line);
      if (tag === 'SettingsLayout') {
        const definition = props.get('screen')?.getText() ?? '';
        assert.match(definition, /title:/, path);
        assert.match(definition, /description:/, path);
        calls.push(path);
        continue;
      }
      if (tag !== 'ScreenHeader' && tag !== 'SettingsPanelFrame') continue;
      calls.push(path);
      assert.ok(props.get('title'), path + ':' + line);
      assert.ok(props.get('description'), path + ':' + line);
      assert.equal(attributes.filter(({ name }) => name.getText() === 'description').length, 1, path + ':' + line);
      const title = props.get('title');
      const description = props.get('description');
      if (ts.isStringLiteral(description)) {
        assert.ok(description.text.trim().length >= 15 && description.text.length <= 125, path);
        if (ts.isStringLiteral(title)) assert.notEqual(description.text.replace(/[.!?]+$/, ''), title.text, path);
      }
    }
  }
  assert.ok(calls.length >= 74);
  for (const path of ['transactions', 'budgets', 'savings', 'accounts', 'settings', 'salary', 'uploads', 'documents', 'benefits', 'insights', 'reports', 'loans', 'about']) {
    assert.ok(calls.some((source) => source.startsWith('features/' + path + '/')), path);
  }
});

test('Home and authentication use the same heading typography, preserving the signed-in profile and auth brand', () => {
  const require = createRequire(import.meta.url);
  const packageRoot = dirname(require.resolve('kmlabs.components.reactnative'));
  const heading = readFileSync(join(packageRoot, 'shared/components/ScreenHeading.js'), 'utf8');
  assert.match(read('shared/components/ScreenHeading.tsx'), /ScreenHeading as SharedHeading.*kmlabs\.components\.reactnative/);
  const home = read('features/home/presentation/HomeDashboardHeader.tsx');
  assert.match(heading, /accessibilityRole: "header"[^\n]*children: title/);
  assert.match(heading, /typography\.bodyLarge, \{ color: colors\.muted \}[^\n]*children: description/);
  assert.doesNotMatch(heading, /numberOfLines|ellipsizeMode/);
  assert.match(home, /<BrandLockup/);
  assert.match(home, /onPress=\{onProfile\}/);
  assert.match(home, /<ScreenHeading title="Home"/);
  assert.doesNotMatch(home, /good morning|hello,|welcome back/i);
  const auth = 'features/auth/presentation/';
  for (const file of ['screens/LoginView.tsx', 'screens/RegisterView.tsx', 'components/PasswordRecoveryHeader.tsx', 'components/VerificationHeader.tsx']) {
    const value = read(auth + file);
    assert.match(value, /<LoginHeader/);
    assert.match(value, /<ScreenHeading title=[\s\S]+description=/);
  }
});

test('the conversation workspace keeps only the compact conversation header and existing actions', () => {
  const view = read('features/chat/presentation/FinancialChatView.tsx');
  const bar = read('features/chat/presentation/ChatTopBar.tsx');
  assert.match(view, /const chatTitle = activeSaved\?\.title \|\| 'New chat'/);
  assert.match(view, /<ChatTopBar title=\{chatTitle\} onNewChat=\{openNewChat\} onOpenList=\{openSavedChats\}/);
  assert.match(view, /header=\{header\}/);
  assert.match(view, /<MessageBubble role="assistant"/);
  assert.doesNotMatch(view, /Show assistant activity|prompts\.map/);
  assert.match(view, /label="New chat"/);
  assert.doesNotMatch(view, /<ScreenHeader|Ask about your ZakaInsights data/);
  assert.match(bar, /export \{ ChatTopBar \} from 'kmlabs\.components\.reactnative'/);
  assert.doesNotMatch(bar, /ScreenHeading|description|subtitle/);
});

test('nested forms describe create, edit and read-only modes without replacing back actions', () => {
  const budget = read('features/budgets/presentation/BudgetItemFormView.tsx');
  assert.match(budget, /model\.readOnly \? 'This budget item can’t be changed\.'/);
  assert.match(budget, /: budgetItem \? 'Update the name, planned amount or dates/);
  assert.match(budget, /: 'Name the item and set a planned amount/);
  assert.match(budget, /onBack=\{isSaving \? undefined : goBack\}/);
});
