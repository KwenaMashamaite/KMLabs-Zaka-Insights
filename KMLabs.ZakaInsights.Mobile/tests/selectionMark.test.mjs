import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';

const asModule = (source) => 'data:text/javascript;base64,' + Buffer.from(source).toString('base64');
const jsx = asModule('export function jsx(type, props) { return { type, props }; } export const jsxs = jsx;');
const native = asModule('export const View = "View", Pressable = "Pressable", Text = "Text"; export const StyleSheet = {create: value => value};');
const react = asModule('export function useState(initial) { return [initial, () => {}]; }');
const icon = asModule('export const ControlIcon = "ControlIcon";');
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

const components = '../src/shared/components/';
const { getAppColors } = await import(await moduleUrl('../src/theme/appTheme.ts'));

for (const mode of ['light', 'dark']) {
  test(mode + ' selection controls always show a stable radio or checkbox outline', async () => {
    const colors = getAppColors(mode);
    const theme = asModule('export function useAppTheme() { return { colors: ' + JSON.stringify(colors) + ' }; }');
    const mark = await moduleUrl(components + 'SelectionMark.tsx', {
      '../../theme/AppThemeProvider': theme, '../../theme/layoutTokens': layout, './ControlIcon': icon,
    });
    const { SelectionMark } = await import(mark);
    for (const multiple of [false, true]) {
      const off = SelectionMark({ multiple, selected: false });
      const on = SelectionMark({ multiple, selected: true });
      assert.equal(off.props.style[0].width, on.props.style[0].width);
      assert.equal(off.props.style[0].height, on.props.style[0].height);
      assert.equal(off.props.style[0].flexShrink, 0);
      assert.equal(off.props.style[2].borderColor, colors.muted);
      assert.equal(on.props.style[2].borderColor, colors.text);
      assert.equal(off.props.children, null);
      assert.equal(on.props.children.type, multiple ? 'ControlIcon' : 'View');
      assert.equal(off.props.importantForAccessibility, 'no-hide-descendants');
    }
    assert.notEqual(SelectionMark({ selected: false }).props.style[1].borderRadius,
      SelectionMark({ selected: false, multiple: true }).props.style[1].borderRadius);

    const { SelectablePanel } = await import(await moduleUrl(components + 'SelectablePanel.tsx', {
      '../../theme/AppThemeProvider': theme, '../../theme/layoutTokens': layout, './Panel': panel, './SelectionMark': mark,
    }));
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
        assert.deepEqual(indicator.props, { selected, multiple });
      }
    }
  });
}
