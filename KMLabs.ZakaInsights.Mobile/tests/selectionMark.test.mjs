import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
import { dirname, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import vm from 'node:vm';
import test from 'node:test';
import ts from 'typescript';

const asModule = (source) => 'data:text/javascript;base64,' + Buffer.from(source).toString('base64');
const jsx = asModule('export function jsx(type, props) { return { type, props }; } export const jsxs = jsx;');
const native = asModule('export const View = "View", Pressable = "Pressable", Text = "Text"; export const StyleSheet = {create: value => value};');
const react = asModule('export function useState(initial) { return [initial, () => {}]; }');
const layout = asModule('export const radius = {sm: 6}, spacing = {sm: 8, xs: 4}, typography = {body: {}, segment: {}};');
const panel = asModule('export const Panel = "Panel";');

async function moduleUrl(path, imports = {}) {
  const source = await readFile(new URL(path, import.meta.url), 'utf8');
  const { outputText } = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ESNext, jsx: ts.JsxEmit.ReactJSX },
  });
  const specs = { 'react/jsx-runtime': jsx, 'react-native': native, react, ...imports };
  return asModule(outputText.replace(/from (["'])([^"']+)\1/g,
    (match, _quote, name) => specs[name] ? 'from ' + JSON.stringify(specs[name]) : match));
}

const load = createRequire(import.meta.url);
const components = resolve(dirname(load.resolve('kmlabs.components.reactnative')), 'shared/components');
async function packageComponent(name, mocks) {
  const path = pathToFileURL(resolve(components, name + '.js'));
  const source = await readFile(path, 'utf8');
  const module = { exports: {} };
  vm.runInNewContext(source, { exports: module.exports, module, require: (specifier) => {
    if (Object.hasOwn(mocks, specifier)) return mocks[specifier];
    throw new Error('Unmocked import: ' + specifier);
  } });
  return module.exports;
}
const { getAppColors } = await import(await moduleUrl('../src/theme/appTheme.ts'));

for (const mode of ['light', 'dark']) {
  test(mode + ' selection controls always show a stable radio or checkbox outline', async () => {
    const colors = getAppColors(mode);
    const stubs = {
      'react/jsx-runtime': await import(jsx),
      'react-native': await import(native),
      react: await import(react),
      '../../theme/AppThemeProvider': { useAppTheme: () => ({ colors }) },
      '../../theme/compactLayoutTokens': await import(layout),
      './Icon': { Icon: 'Icon' },
      './Controls': await import(panel),
    };
    const { SelectionMark } = await packageComponent('SelectionMark', stubs);
    for (const multiple of [false, true]) {
      const off = SelectionMark({ multiple, selected: false });
      const on = SelectionMark({ multiple, selected: true });
      assert.equal(off.props.style[0].width, on.props.style[0].width);
      assert.equal(off.props.style[0].height, on.props.style[0].height);
      assert.equal(off.props.style[0].flexShrink, 0);
      assert.equal(off.props.style[2].borderColor, colors.muted);
      assert.equal(on.props.style[2].borderColor, colors.text);
      assert.equal(off.props.children, null);
      assert.equal(on.props.children.type, multiple ? 'Icon' : 'View');
      assert.equal(off.props.importantForAccessibility, 'no-hide-descendants');
    }
    assert.notEqual(SelectionMark({ selected: false }).props.style[1].borderRadius,
      SelectionMark({ selected: false, multiple: true }).props.style[1].borderRadius);

    const { SelectablePanel } = await packageComponent('SelectablePanel', {
      ...stubs, './SelectionMark': { SelectionMark },
    });
    for (const multiple of [false, true]) {
      for (const selected of [false, true]) {
        const onPress = () => {};
        const card = SelectablePanel({ label: 'Matching transactions', selected, multiple, onPress });
        const [copy, indicator] = card.props.children.props.children;
        assert.equal(copy.type, 'View');
        assert.equal(card.props.onPress, onPress);
        assert.equal(card.props.accessibilityRole, multiple ? 'checkbox' : 'radio');
        assert.equal(card.props.accessibilityState.checked, selected);
        assert.equal(indicator.type, SelectionMark);
        assert.deepEqual({ ...indicator.props }, { selected, multiple });
      }
    }
  });
}
