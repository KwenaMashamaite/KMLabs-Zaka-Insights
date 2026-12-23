import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

const read = file => readFileSync(new URL('../' + file, import.meta.url), 'utf8');
const element = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap(item => find(item, type)) : !node?.props ? [] :
  [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];
const native = { View: 'View', Text: 'Text', Image: 'Image', ScrollView: 'ScrollView', StyleSheet: { create: value => value, hairlineWidth: 1 } };
const hooks = {
  useState: value => [typeof value === 'function' ? value() : value, () => {}], useRef: current => ({ current }),
  useMemo: fn => fn(), useCallback: fn => fn, useEffect() {}, useSyncExternalStore: (_, snapshot) => snapshot(),
};
function load(file, modules = {}) {
  const exports = {};
  const defaults = { 'react/jsx-runtime': { jsx: element, jsxs: element, Fragment: 'Fragment' },
    react: hooks, 'react-native': native,
    AppThemeProvider: { useAppTheme: () => ({ colors: {}, themeMode: 'dark' }) },
    layoutTokens: { spacing: {}, typography: {} } };
  const compiled = ts.transpileModule(read('src/' + file), { compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX } });
  new Function('require', 'exports', compiled.outputText)(specifier => {
    const name = specifier.split('/').at(-1);
    return modules[specifier] ?? modules[name] ?? defaults[specifier] ?? defaults[name] ?? { [name]: name };
  }, exports);
  return exports;
}
const ref = 'abcdef0123456789abcdef0123456789';
const failure = { id: 1, state: 'failed', message: 'Hey there', error: { kind: 'server', referenceId: ref } };

test('a failed unconfirmed request presents exactly one actionable error and retains its support reference', () => {
  const { ChatTurnFeedback } = load('features/chat/presentation/ChatTurnFeedback.tsx', {
    errorPresentation: { errorPresentation: error => ({ heading: 'Couldn’t get a response', icon: 'alert', message: 'Your message is still here. Reference: ' + error.referenceId }) },
  });
  let checked = 0, continued = 0, retried = 0, edited = 0;
  const props = { turn: failure, current: true, reconciling: true,
    onCheckStatus: () => checked++, onContinue: () => continued++, onRetry: () => retried++, onEdit: () => edited++ };
  const tree = ChatTurnFeedback(props);
  const [notice] = find(tree, 'FeedbackNotice');
  assert.equal(find(tree, 'FeedbackNotice').length, 1);
  assert.equal(find(tree, 'ErrorNotice').length, 0);
  assert.deepEqual(find(tree, 'ActionButton').map(({ label }) => label), ['Continue chat']);
  find(tree, 'ActionButton')[0].onPress();
  assert.equal(continued, 1);
  assert.equal(notice.actionLabel, 'Check status');
  assert.equal(notice.message.split(ref).length, 2);
  notice.onAction();
  assert.deepEqual([checked, retried, edited], [1, 0, 0]);
  const resolved = ChatTurnFeedback({ ...props, reconciling: false });
  assert.equal(find(resolved, 'ErrorNotice').length, 1);
  assert.equal(find(resolved, 'FeedbackNotice').length, 0);
  find(resolved, 'ActionButton').find(p => p.label === 'Retry').onPress();
  assert.equal(retried, 1);
  assert.equal(find(ChatTurnFeedback({ ...props, current: false, reconciling: false }), 'ActionButton').length, 0);
  const blocked = ChatTurnFeedback({ ...props, reconciling: false, turn: { ...failure, writeRetryBlocked: true } });
  assert.equal(find(blocked, 'ActionButton').find(p => p.label === 'Retry').disabled, true);
  assert.equal(find(blocked, 'ActionButton').find(p => p.label === 'Edit message').disabled, true);
  const abandoned = ChatTurnFeedback({ ...props, reconciling: false, turn: { ...failure, state: 'unconfirmed', writeRetryBlocked: true } });
  assert.equal(find(abandoned, 'FeedbackNotice').length, 1);
  assert.equal(find(abandoned, 'ActionButton').length, 0);
});

test('the workspace places the shared composer after the flexible transcript and gives the latest failure sole control of recovery', () => {
  let turns = [{ ...failure, approvalStatus: 'Could not confirm that the prior request stopped.' }];
  let needsCheck = true;
  const conversation = { snapshot: () => turns, pendingSnapshot: () => [], subscribe() {}, activeSessionId: () => null,
    needsReconciliation: () => needsCheck, continueAfterUnconfirmed() {}, canSubmit: () => !needsCheck, stop() {}, retry() {} };
  const { FinancialChatView } = load('features/chat/presentation/FinancialChatView.tsx', {
    'kmlabs.components.reactnative': { ChatComposer: 'ChatComposer', ChatImagePreview: 'ChatImagePreview', MessageBubble: 'MessageBubble' },
    '@react-navigation/native': { useFocusEffect() {} },
    useChatHistoryChanges: { useChatHistoryChanges: () => ({}) },
    ChatHistoryChangesProvider: { useChatHistoryChanges: () => ({}) },
    financialConversationSession: { financialConversationSession: () => ({ conversation, activity: {} }) },
    financialChatIdentity: { financialChatProductName: 'Mashankura' },
    useWorkspacePosition: { useWorkspacePosition: (_, value) => [value, () => {}] },
    useLoadBoundary: { useLoadBoundary: () => ({ data: true, activity: 'idle' }) },
    useLoadRefreshControl: { useLoadRefreshControl: () => undefined },
    chatAttachments: { maximumChatImages: 3 },
  });
  const render = () => FinancialChatView({ client: {}, onRelated() {} });
  let tree = render();
  assert.equal(tree.type, 'Screen');
  assert.equal(tree.props.scroll, false);
  const [scroller] = find(tree, 'ScrollView');
  assert.equal(scroller.style.flex, 1);
  assert.equal(scroller.onLayout, scroller.onContentSizeChange);
  assert.equal(find(tree, 'FeedbackNotice').length, 0);
  assert.equal(find(tree, 'ChatTurnFeedback').length, 1);
  assert.equal(find(tree, 'ChatTurnFeedback')[0].reconciling, true);
  assert.equal(find(tree, 'ChatComposer')[0].inputDisabled, false);
  assert.equal(find(tree, 'ChatTurnFeedback')[0].onContinue, conversation.continueAfterUnconfirmed);
  assert.equal(find(tree, 'ChatComposer')[0].sendEnabled, false);
  needsCheck = false; turns = [failure];
  assert.equal(find(render(), 'ChatComposer')[0].sendEnabled, true);
  turns = [{ id: 2, state: 'waiting', message: 'One more thing' }];
  tree = render();
  const [composer] = find(tree, 'ChatComposer');
  assert.equal(composer.inputDisabled, false);
  assert.equal(composer.sendEnabled, true);
  assert.equal(composer.sendAccessibilityLabel, 'Send follow-up');
  assert.equal(composer.onStopResponse, conversation.stop);
  assert.equal(composer.dictationDisabled, true);
});

test('app-wide keyboard avoidance follows PerfRevMate and bottom navigation hides during typing', () => {
  const frame = load('shared/components/Screen.tsx', {
    'kmlabs.components.reactnative': { ScreenFrame: 'ScreenFrame' },
  }).Screen({ children: 'Content', scroll: false });
  assert.equal(find(frame, 'ScreenFrame')[0].keyboardBehavior, 'padding');
  assert.match(read('src/features/auth/presentation/components/AuthScreenLayout.tsx'), /keyboardBehavior="padding"/);
  assert.equal(JSON.parse(read('app.json')).expo.android.softwareKeyboardLayoutMode, 'resize');
  const { MainTabBar } = load('application/navigation/MainTabBar.tsx', {
    'kmlabs.components.reactnative': { AppTabBar: 'AppTabBar', useKeyboardVisible: () => true },
    mainTabSelection: { getFocusedTabKey: () => undefined }, moreMenuNavigation: { getActiveMoreDestination: () => undefined },
  });
  assert.equal(MainTabBar({ state: { routes: [] }, descriptors: {} }), null);
});
