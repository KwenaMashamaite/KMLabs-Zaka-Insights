import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';

function component(name, react, extra = {}) {
  const url = new URL('../src/shared/feedback/' + name + '.tsx', import.meta.url);
  const code = ts.transpileModule(readFileSync(url, 'utf8'), { compilerOptions: {
    module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
  } }).outputText;
  const jsx = (type, props) => ({ type, props });
  const exports = {};
  const modules = { react, 'react-native': { View: 'View' }, 'react/jsx-runtime': { jsx, jsxs: jsx },
    './SuccessToast': { SuccessToast: 'SuccessToast' }, ...extra };
  new Function('require', 'exports', code)((key) => modules[key], exports);
  return exports;
}

function hooks(contextValue) {
  let cursor = 0;
  const slots = [];
  const pending = [];
  const next = () => cursor++;
  return {
    render(view) {
      cursor = 0;
      const output = view();
      for (const task of pending.splice(0)) task();
      return output;
    },
    react: {
      createContext: () => ({ Provider: 'Provider' }),
      useContext: () => contextValue,
      useState(init) {
        const i = next();
        if (!(i in slots)) slots[i] = init;
        return [slots[i], (value) => { slots[i] = value; }];
      },
      useRef(initial) {
        const i = next();
        return slots[i] ??= { current: initial };
      },
      useCallback(fn) {
        const i = next();
        return slots[i] ??= fn;
      },
      useEffect(fn, deps) {
        const i = next();
        const old = slots[i];
        if (old && deps.every((dep, j) => Object.is(dep, old.deps[j]))) return;
        pending.push(() => {
          old?.cleanup?.();
          slots[i] = { deps, cleanup: fn() };
        });
      },
    },
  };
}

test('one bottom toast is shown and expires exactly two seconds after the latest action', (context) => {
  context.mock.timers.enable({ apis: ['setTimeout'] });
  const h = hooks();
  const { SuccessToastScope } = component('SuccessToastScope', h.react);
  const render = () => h.render(() => SuccessToastScope({ render: (toast) => toast }));
  let expired = 0;
  render().props.value({ title: 'Saved', onExpire: () => expired++ });
  assert.equal(render().props.children.props.message.title, 'Saved');
  context.mock.timers.tick(1500);
  render().props.value({ title: 'Token copied' });
  assert.equal(expired, 1);
  assert.equal(render().props.children.props.message.title, 'Token copied');
  context.mock.timers.tick(1999);
  assert.equal(render().props.children.props.message.title, 'Token copied');
  context.mock.timers.tick(1);
  assert.equal(render().props.children, null);
});

test('success trigger reports once and does not render an inline result', () => {
  const events = [];
  const h = hooks((event) => events.push(event));
  const { SuccessFeedback } = component('SuccessFeedback', h.react, { './SuccessToastScope': { SuccessToastContext: {} } });
  let consumed = 0;
  const render = () => h.render(() => SuccessFeedback({ title: 'Statement removed', onShown: () => consumed++ }));
  assert.equal(render(), null);
  assert.equal(render(), null);
  assert.equal(consumed, 1);
  assert.deepEqual(events.map(({ title }) => title), ['Statement removed']);
});
