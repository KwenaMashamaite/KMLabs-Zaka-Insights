import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { readdirSync, readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';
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
      assert.ok(!props.has('showBrand') && !props.has('brand'), path + ':' + line);
      for (const name of ['eyebrow', 'subtitle']) {
        const label = props.get(name);
        if (label && ts.isStringLiteral(label)) assert.notEqual(label.text, 'ZakaInsights', path + ':' + line);
      }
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
  assert.ok(calls.length >= 72);
  for (const path of ['transactions', 'budgets', 'savings', 'accounts', 'settings', 'salary', 'uploads', 'documents', 'benefits', 'insights', 'reports', 'loans', 'about']) {
    assert.ok(calls.some((source) => source.startsWith('features/' + path + '/')), path);
  }
});

test('Home uses one prominent brand heading, retains its description and opens the profile', () => {
  const require = createRequire(import.meta.url);
  const packageRoot = dirname(require.resolve('kmlabs.components.reactnative'));
  const heading = readFileSync(join(packageRoot, 'shared/components/ScreenHeading.js'), 'utf8');
  assert.match(read('shared/components/ScreenHeading.tsx'), /ScreenHeading as SharedHeading.*kmlabs\.components\.reactnative/);
  const home = read('features/home/presentation/HomeDashboardHeader.tsx');
  assert.match(heading, /accessibilityRole: "header"[^\n]*children: title/);
  assert.match(heading, /typography\.bodyLarge, \{ color: colors\.muted \}[^\n]*children: description/);
  assert.doesNotMatch(heading, /numberOfLines|ellipsizeMode/);
  assert.equal((home.match(/<BrandLockup markSize=\{40\} nameVariant="prominent" \/>/g) ?? []).length, 1);
  assert.match(home, /<View style=\{styles\.brandRow\}>[\s\S]*<BrandLockup[\s\S]*onPress=\{onProfile\}[\s\S]*typography\.bodyLarge/);
  const lockupHosts = files.filter((path) => markup(path).some(({ tag }) => tag === 'BrandLockup'));
  assert.deepEqual([...lockupHosts].sort(), [
    'features/auth/presentation/components/IntroHeader.tsx',
    'features/auth/presentation/components/StartupBrand.tsx',
    'features/home/presentation/HomeDashboardHeader.tsx',
  ]);
  assert.match(home, /onPress=\{onProfile\}/);
  assert.doesNotMatch(home, /<ScreenHeading|>Home<|isHeading=\{false\}/);
  assert.match(home, /Review your statement balances, cash flow and recent transactions\./);
  const brand = read('shared/components/BrandLockup.tsx');
  assert.match(brand, /isHeading = true/);
  assert.match(brand, /nameVariant = 'default'/);
  assert.match(brand, /nameVariant === 'prominent' && typography\.sectionTitle/);
  assert.match(brand, /accessibilityRole=\{isHeading \? "header" : undefined\}/);
  assert.match(brand, /<Image accessibilityElementsHidden/);
  assert.doesNotMatch(home, /good morning|hello,|welcome back/i);
  const auth = 'features/auth/presentation/';
  for (const file of ['screens/LoginView.tsx', 'screens/RegisterView.tsx', 'components/PasswordRecoveryHeader.tsx', 'components/VerificationHeader.tsx']) {
    const value = read(auth + file);
    assert.doesNotMatch(value, /<LoginHeader|<BrandLockup/);
    assert.match(value, /<ScreenHeading title=[\s\S]+description=[\s\S]+<BackLink label="Back"/);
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


test('shared screen header renders the accessible Back link after the description and retains actions', () => {
  const module = { exports: {} };
  const element = (type, props) => ({ type, props });
  const mocks = {
    'react/jsx-runtime': { jsx: element, jsxs: element },
    'react-native': { View: 'View', Text: 'Text', StyleSheet: { create: (style) => style } },
    'kmlabs.components.reactnative': { ScreenHeader: 'SharedHeader', BackLink: 'BackLink' },
    '../../theme/AppThemeProvider': { useAppTheme: () => ({ colors: { informationText: '#eee' } }) },
    '../../theme/layoutTokens': { spacing: { screen: 20, md: 12, sm: 8 }, typography: { compactLabel: { fontSize: 12 } } },
  };
  const source = ts.transpileModule(read('shared/components/ScreenHeader.tsx'), {
    compilerOptions: { jsx: ts.JsxEmit.ReactJSX, module: ts.ModuleKind.CommonJS },
  }).outputText;
  runInNewContext(source, { module, exports: module.exports, require: (id) => mocks[id] });
  let backCalls = 0;
  const props = { title: 'About ZakaInsights', description: 'Find out what each part does.', subtitle: 'More details' };
  const action = element('Action', {});
  const titleAction = element('TitleAction', {});
  const [heading, navigation, subtitle] = module.exports.ScreenHeader({ ...props, titleAction, action, onBack: () => backCalls++ }).props.children;
  assert.equal(heading.type, 'SharedHeader');
  assert.equal(heading.props.title, props.title);
  assert.equal(heading.props.description, props.description);
  assert.equal(heading.props.subtitle, undefined);
  assert.equal(subtitle.type, 'Text');
  assert.equal(subtitle.props.children, props.subtitle);
  assert.equal(subtitle.props.style[1].color, '#eee');
  assert.equal(heading.props.titleAction, titleAction);
  assert.equal(heading.props.brand, undefined);
  assert.equal(heading.props.onBack, undefined);
  const [back, trailing] = navigation.props.children;
  assert.equal(back.type, 'BackLink');
  assert.equal(back.props.label, 'Back');
  back.props.onPress();
  assert.equal(backCalls, 1);
  assert.equal(trailing.props.children, action);
  assert.equal(module.exports.ScreenHeader(props).props.children[1], null);
  const titleOnly = module.exports.ScreenHeader({ title: props.title, description: props.description });
  assert.equal(titleOnly.props.children[2], null);
});


test('transaction edit and history headers do not duplicate transaction-card metadata', () => {
  const root = 'features/transactions/presentation/screens/';
  for (const file of ['SplitTransactionView.tsx', 'ChangeTransactionCategoryView.tsx',
    'EditTransactionDescriptionView.tsx', 'OverrideHistoryView.tsx']) {
    const [header] = markup(root + file).filter(({ tag }) => tag === 'ScreenHeader');
    assert.ok(header.attributes.some(({ name }) => name.getText() === 'onBack'));
    assert.ok(!header.attributes.some(({ name }) => name.getText() === 'subtitle'));
  }
  assert.match(read(root + 'SplitTransactionView.tsx'), /const meta = \[formatDate\(record\.date\), record\.provider, account\]/);
  assert.match(read(root + 'SplitTransactionView.tsx'), /<Text style=\{\[typography\.caption, \{ color: colors\.muted \}\]\}>\{meta\}<\/Text>/);
});

test('detail and result views keep one header Back action without a second Back button', () => {
  for (const path of [
    'features/documents/presentation/DocumentAccessView.tsx',
    'features/salary/presentation/SalaryDocumentView.tsx',
    'features/transactions/presentation/screens/FutureOverrideDetailView.tsx',
    'features/transactions/presentation/screens/TransactionLedgerSummaryView.tsx',
    'features/uploads/presentation/UploadsView.tsx',
  ]) {
    assert.match(read(path), /<ScreenHeader[\s\S]+?onBack=/, path);
    assert.doesNotMatch(read(path), /<ActionButton label="Back(?: to [^"]+)?"|<ConfirmationActions cancelLabel="Back"/, path);
  }
});
