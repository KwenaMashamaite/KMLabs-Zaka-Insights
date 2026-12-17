import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const read = (path) => readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
const jsx = (type, props) => ({ type, props });

function load(path, imports) {
  const { outputText } = ts.transpileModule(read(path), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  });
  const exports = {};
  new Function('require', 'exports', outputText)((id) => {
    if (id === 'react/jsx-runtime') return { jsx, jsxs: jsx };
    assert.ok(Object.hasOwn(imports, id), id);
    return imports[id];
  }, exports);
  return exports;
}

const actions = load('shared/components/ConfirmationActions.tsx', {
  './ActionButton': { ActionButton: 'ActionButton' },
  './SheetActionFooter': { SheetActionFooter: 'SheetActionFooter' },
});
const { ConfirmationSheet } = load('shared/components/ConfirmationSheet.tsx', {
  './BottomSheet': { BottomSheet: 'BottomSheet' },
  './ConfirmationActions': actions,
});

test('the confirmation sheet footer only confirms; the X runs the original cancel callback', () => {
  const calls = [];
  const sheet = ConfirmationSheet({ visible: true, title: 'Delete account?', confirmLabel: 'Delete',
    danger: true, onCancel: () => calls.push('cancel'), onConfirm: () => calls.push('confirm') });
  assert.equal(sheet.type, 'BottomSheet');
  assert.equal(sheet.props.dismissible, true);
  const confirm = sheet.props.footer.type(sheet.props.footer.props).props.children;
  assert.equal(confirm.type, 'ActionButton');
  assert.equal(confirm.props.label, 'Delete');
  assert.equal(confirm.props.variant, 'danger');
  sheet.props.onClose();
  assert.deepEqual(calls, ['cancel']);
  confirm.props.onPress();
  assert.deepEqual(calls, ['cancel', 'confirm']);
});

test('busy confirmations keep dismissal and duplicate submissions guarded', () => {
  const props = { visible: true, title: 'Saving', confirmLabel: 'Save', busy: true, confirmDisabled: true,
    onCancel() {}, onConfirm() {} };
  const sheet = ConfirmationSheet(props);
  assert.equal(sheet.props.dismissible, false);
  const button = sheet.props.footer.type(sheet.props.footer.props).props.children;
  assert.equal(button.props.busy, true);
  assert.equal(button.props.disabled, true);
  assert.equal(ConfirmationSheet({ ...props, hideActionsWhenBusy: true }).props.footer, undefined);
});

test('full-screen forms keep their explicit cancel action', () => {
  const cancel = () => {};
  const form = actions.ConfirmationActions({ confirmLabel: 'Save', onCancel: cancel, onConfirm() {} });
  assert.deepEqual(form.props.children.map(({ props }) => props.label), ['Cancel', 'Save']);
  assert.equal(form.props.children[0].props.onPress, cancel);
});

test('app-owned bottom sheets do not render a duplicate dismiss action', () => {
  const violations = [];
  const dir = new URL('../src/', import.meta.url);
  for (const entry of readdirSync(dir, { recursive: true, withFileTypes: true })) {
    if (!entry.isFile() || !entry.name.endsWith('.tsx')) continue;
    const filename = entry.parentPath + '/' + entry.name;
    const source = ts.createSourceFile(filename, readFileSync(filename, 'utf8'), ts.ScriptTarget.Latest, true);
    function visit(node, insideSheet = false) {
      const tag = ts.isJsxElement(node) ? node.openingElement : ts.isJsxSelfClosingElement(node) ? node : undefined;
      const name = tag?.tagName.getText(source);
      const isSheet = /^(BottomSheet|SharedBottomSheet|ConfirmationSheet|BudgetConfirmationSheet)$/.test(name ?? '');
      if (insideSheet && (name === 'ConfirmationActions' || /^(ActionButton|OutlineButton|SheetAction)$/.test(name ?? '')
        && tag.attributes.properties.some((attr) => ts.isJsxAttribute(attr) && attr.name.getText(source) === 'label'
          && attr.initializer && ts.isStringLiteral(attr.initializer) && /^(cancel|close|dismiss|keep it|not now)$/i.test(attr.initializer.text)))) {
        violations.push(entry.name + ':' + (source.getLineAndCharacterOfPosition(tag.getStart()).line + 1));
      }
      ts.forEachChild(node, (child) => visit(child, insideSheet || isSheet));
    }
    visit(source);
  }
  assert.deepEqual(violations, []);
});
