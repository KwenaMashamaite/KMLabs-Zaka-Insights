import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const source = (path) => readFileSync(new URL('../src/' + path, import.meta.url), 'utf8');
const js = ts.transpileModule(source('shared/components/BottomSheet.tsx'), {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;

function sheetHarness() {
  let frameKey = 0;
  let mountedFrame;
  let dismissed = 0;
  const element = (type, props, key) => ({ type, props, key });
  const modules = {
    react: { useState: () => [frameKey, (update) => { frameKey = update(frameKey); }] },
    'react/jsx-runtime': { jsx: element, jsxs: element },
    'react-native': { View: 'View', StyleSheet: { create: (styles) => styles } },
    'kmlabs.components.reactnative': { BottomSheet: 'SharedBottomSheet' },
    AppThemeProvider: { useAppTheme: () => ({ colors: {} }) },
    layoutTokens: { radius: {} },
    SessionActivity: { useSessionInteraction: () => undefined },
  };
  const exports = {};
  new Function('require', 'exports', js)((path) => modules[path] ?? modules[path.split('/').at(-1)] ?? {}, exports);

  function render(props = {}) {
    const frame = exports.BottomSheet({
      title: 'Editor', visible: true, onClose: () => { dismissed++; }, ...props,
    });
    if (!frame) mountedFrame = undefined;
    else if (!mountedFrame || frame.key !== mountedFrame.key) mountedFrame = { key: frame.key, latched: false };
    return frame;
  }

  // The native shared frame latches once it accepts a dismissal. The child
  // can close back into a previous stage while the owning editor stays visible.
  function close(props) {
    const frame = render(props);
    if (!frame || frame.props.closeDisabled || mountedFrame.latched) return;
    mountedFrame.latched = true;
    frame.props.onClose();
  }

  return { render, close, dismissed: () => dismissed };
}

test('one visible editor can dismiss a picker and then dismiss its restored parent', () => {
  const sheet = sheetHarness();
  let stage = 'Picker';
  const onClose = () => { stage = stage === 'Picker' ? 'Editor' : 'Closed'; };
  sheet.close({ title: stage, onClose });
  assert.equal(stage, 'Editor');
  sheet.close({ title: stage, onClose });
  assert.equal(stage, 'Closed');
});

test('an inactive sheet has no mounted frame, and reopening enables dismissal', () => {
  const sheet = sheetHarness();
  assert.equal(sheet.render({ visible: false }), null);
  sheet.close();
  assert.equal(sheet.dismissed(), 1);
  assert.equal(sheet.render({ visible: false }), null);
  sheet.close();
  assert.equal(sheet.dismissed(), 2);
});

test('a busy sheet stays mounted and blocks all native dismissal sources', () => {
  const sheet = sheetHarness();
  const busy = sheet.render({ dismissible: false });
  assert.equal(busy.props.closeDisabled, true);
  busy.props.onClose();
  assert.equal(sheet.dismissed(), 0);
  assert.equal(sheet.render().key, busy.key);
  sheet.close();
  assert.equal(sheet.dismissed(), 1);
});

test('multi-stage category and transaction sheets give each stage its own frame', () => {
  assert.match(source('features/transactions/presentation/components/GroupingCategoryEditor.tsx'),
    /<BottomSheet key=\{choice \? 'choice-' \+ choice\.title : rule \? 'rule' : 'category'\}/);
  assert.match(source('features/transactions/presentation/components/TransactionActionSheet.tsx'),
    /<BottomSheet key=\{page\}/);
});

test('saved-chat deletion replaces the history sheet rather than stacking it', () => {
  assert.match(source('features/chat/presentation/SavedConversationsView.tsx'),
    /if \(deleteTarget\) return <ConfirmationSheet[\s\S]*return <ChatSessionSheet/);
});
