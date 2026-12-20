import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import test from 'node:test';
import ts from 'typescript';

const src = new URL('../src/', import.meta.url);
const jsx = (type, props) => ({ type, props });
function load(name) {
  const file = new URL(name, src);
  const code = ts.transpileModule(readFileSync(file, 'utf8'), { compilerOptions: {
    module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
  } }).outputText;
  const exports = {};
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    'react-native': { View: 'View', Text: 'Text', StyleSheet: { create: (s) => s } },
    AppThemeProvider: { useAppTheme: () => ({ colors: { text: 'text', muted: 'muted' } }) },
    layoutTokens: { spacing: {}, typography: {} },
  };
  new Function('require', 'exports', code)((name) => {
    const key = name.split('/').at(-1);
    return modules[name] ?? modules[key] ?? { [key]: key };
  }, exports);
  return exports;
}

test('loading, initial failure and an empty response have distinct presentations', () => {
  const { LoadBoundary } = load('shared/feedback/LoadBoundary.tsx');
  const onRetry = () => {};
  const onEmptyAction = () => {};
  const failure = { kind: 'network' };
  const render = (state, empty = true) => LoadBoundary({ state, loadingLabel: 'Loading items', failureTitle: 'Couldn’t load items',
    empty, emptyTitle: 'No items', emptyMessage: 'Items appear here.', onRetry, emptyActionLabel: 'Add item', onEmptyAction, children: 'rows' });

  assert.equal(render({ data: undefined, activity: 'initial' }).type, 'LoadingSkeleton');
  const initialFailure = render({ data: undefined, activity: 'idle', failure });
  assert.equal(initialFailure.type, 'ErrorState');
  assert.equal(initialFailure.props.onRetry, onRetry);
  const [, emptyState] = render({ data: [], activity: 'idle' }).props.children;
  assert.equal(emptyState.type, 'EmptyState');
  assert.equal(emptyState.props.onAction, onEmptyAction);
  const [notice, retained] = render({ data: [], activity: 'idle', failure }).props.children;
  assert.equal(notice.type, 'ErrorNotice');
  assert.equal(notice.props.retained, true);
  assert.equal(retained.type, 'EmptyState');
  assert.equal(render({ data: ['item'], activity: 'idle', failure }, false).props.children[1], 'rows');
});

test('an empty state has a neutral heading and no action without an explicit callback', () => {
  const { EmptyState } = load('shared/feedback/EmptyState.tsx');
  const body = EmptyState({ title: 'No budget items yet', icon: 'budgets', message: 'Use Add item to get started.', actionLabel: 'Add item' });
  assert.equal(body.type, 'Panel');
  assert.equal(body.props.children[0].props.name, 'budgets');
  assert.equal(body.props.children[1].props.accessibilityRole, 'header');
  assert.equal(body.props.children[3], null);
  const action = () => {};
  assert.equal(EmptyState({ title: 'No results', actionLabel: 'Clear search', onAction: action }).props.children[3].props.onPress, action);
});

test('no-data and initial-loading screens do not regress to info notices', () => {
  const offenders = [];
  const root = fileURLToPath(src);
  for (const name of readdirSync(root, { recursive: true }).filter((path) => path.endsWith('.tsx'))) {
    const contents = readFileSync(new URL(name, src), 'utf8');
    const file = ts.createSourceFile(name, contents, ts.ScriptTarget.Latest, true, ts.ScriptKind.TSX);
    function inspect(node) {
      if ((ts.isJsxSelfClosingElement(node) || ts.isJsxOpeningElement(node)) && node.tagName.getText(file) === 'FeedbackNotice') {
        const title = node.attributes.properties.find((p) => ts.isJsxAttribute(p) && p.name.getText(file) === 'title');
        const expression = title?.initializer?.getText(file) ?? '';
        if (/["'`](No (?:matching |other budget |budget |eligible |new savings|usage |utilisation |statements|monthly targets|payslips|report activity|breakdown|spending|summaries|reportable)|(?:Opening|Loading) )/.test(expression)) {
          offenders.push(name + ': ' + expression);
        }
      }
      ts.forEachChild(node, inspect);
    }
    inspect(file);
  }
  assert.deepEqual(offenders, []);
});

test('screens import the shared state components they render', () => {
  const stateComponents = new Set(['EmptyState', 'ErrorState', 'LoadingSkeleton', 'StateText']);
  const missing = [];
  const root = fileURLToPath(src);
  for (const path of readdirSync(root, { recursive: true }).filter((name) => name.endsWith('.tsx'))) {
    const source = readFileSync(new URL(path, src), 'utf8');
    const file = ts.createSourceFile(path, source, ts.ScriptTarget.Latest, true, ts.ScriptKind.TSX);
    const imported = new Set(file.statements.flatMap((statement) => {
      if (!ts.isImportDeclaration(statement) || statement.importClause?.isTypeOnly) return [];
      const bindings = statement.importClause?.namedBindings;
      return bindings && ts.isNamedImports(bindings)
        ? bindings.elements.filter(({ isTypeOnly }) => !isTypeOnly).map(({ name }) => name.text)
        : [];
    }));
    function inspect(node) {
      if ((ts.isJsxSelfClosingElement(node) || ts.isJsxOpeningElement(node)) && ts.isIdentifier(node.tagName)) {
        const component = node.tagName.text;
        if (stateComponents.has(component) && !imported.has(component)) missing.push(path + ': ' + component);
      }
      ts.forEachChild(node, inspect);
    }
    inspect(file);
  }
  assert.deepEqual([...new Set(missing)].sort(), []);
});
