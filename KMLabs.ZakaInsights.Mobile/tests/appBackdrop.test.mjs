import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import React from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import ts from 'typescript';

const source = (path) => readFileSync(new URL(path, import.meta.url), 'utf8');

function load(path, requireModule) {
  const { outputText } = ts.transpileModule(source(path), { compilerOptions: {
    target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX,
  } });
  const module = { exports: {} };
  const require = (name) => name === 'react/jsx-runtime'
    ? runtime : requireModule(name);
  new Function('require', 'module', 'exports', outputText)(require, module, module.exports);
  return module.exports;
}

const runtime = await import('react/jsx-runtime');
const { appBackdrop, appBackdropAspectRatio } = load('../src/theme/appBackdrop.ts', (name) => name.split('/').at(-1));
const { resolveThemePreference } = load('../src/theme/themePreference.ts', (name) => {
  throw new Error('Unexpected dependency ' + name);
});
const View = ({ children, style }) => React.createElement('div', { 'data-native-style': JSON.stringify(style) }, children);
const Image = ({ source: asset, style }) => React.createElement('i', {
  'data-image': asset, 'data-width': style.width, 'data-height': style.height,
});
const native = { Image, View, StyleSheet: { create: (styles) => styles, absoluteFill: {} } };
const colors = { background: '#F6F7F8', surface: '#FFFFFF' };

test('the artwork uses distinct bundled files of the same portrait size', () => {
  const dark = readFileSync(new URL('../assets/' + appBackdrop.dark, import.meta.url));
  const light = readFileSync(new URL('../assets/' + appBackdrop.light, import.meta.url));
  const width = dark.readUInt32BE(16);
  const height = dark.readUInt32BE(20);
  assert.equal(appBackdropAspectRatio, width / height);
  assert.equal(light.toString('ascii', 8, 16), 'WEBPVP8 ');
  assert.equal(light.readUInt16LE(26) & 0x3fff, width);
  assert.equal(light.readUInt16LE(28) & 0x3fff, height);
  assert.notEqual(appBackdrop.dark, appBackdrop.light);
});

test('the screen backdrop follows System or a manual theme and still covers a taller viewport', () => {
  let themeMode = resolveThemePreference('system', 'dark');
  const { ScreenBackdrop } = load('../src/shared/components/ScreenBackdrop.tsx', (name) => {
    if (name === 'react') return { useState: () => [{ width: 360, height: 850 }, () => {}] };
    if (name === 'react-native') return native;
    if (name.endsWith('/appBackdrop')) return { appBackdrop, appBackdropAspectRatio };
    if (name.endsWith('/AppThemeProvider')) return { useAppTheme: () => ({ colors, themeMode }) };
    throw new Error('Unexpected dependency ' + name);
  });
  for (const mode of ['home', 'subtle', 'standard']) {
    themeMode = resolveThemePreference('system', 'dark');
    assert.match(renderToStaticMarkup(React.createElement(ScreenBackdrop, { mode })), /screen-backdrop-dark\.png/);
    themeMode = resolveThemePreference('system', 'light');
    const html = renderToStaticMarkup(React.createElement(ScreenBackdrop, { mode }));
    assert.match(html, /screen-backdrop-light\.webp/);
    assert.doesNotMatch(html, /screen-backdrop-dark/);
    assert.ok(Number(html.match(/data-width="([^"]+)"/)[1]) >= 360);
    assert.ok(Number(html.match(/data-height="([^"]+)"/)[1]) >= 850);
    themeMode = resolveThemePreference('dark', 'light');
    assert.match(renderToStaticMarkup(React.createElement(ScreenBackdrop, { mode })), /screen-backdrop-dark\.png/);
  }
});

test('welcome artwork uses the same theme source and does not lose the bottom fade', () => {
  const svg = ({ children }) => React.createElement(React.Fragment, null, children);
  const { StartupWelcomeBackdrop } = load('../src/features/auth/presentation/components/StartupWelcomeBackdrop.tsx', (name) => {
    if (name === 'react-native') return native;
    if (name === 'react-native-svg') return { __esModule: true, default: svg, Defs: svg, LinearGradient: svg, Stop: svg, Rect: svg };
    if (name.endsWith('/appBackdrop')) return { appBackdrop, appBackdropAspectRatio };
    throw new Error('Unexpected dependency ' + name);
  });
  for (const themeMode of ['light', 'dark']) {
    const html = renderToStaticMarkup(React.createElement(StartupWelcomeBackdrop, { colors, themeMode, width: 360, height: 500 }));
    assert.ok(html.includes(appBackdrop[themeMode]));
  }
  assert.match(source('../src/features/auth/presentation/components/StartupWelcomeBackdrop.tsx'), /LinearGradient[\s\S]+stopOpacity="1"/);
});

test('Settings inherits the app-wide themed brand without replacing it with a dark-only asset', () => {
  const root = source('../App.tsx');
  const settings = source('../src/features/settings/presentation/SettingsWorkspace.tsx');
  assert.match(root, /brand: MobileBrand = \{ backdrops: appBackdrop \}/);
  assert.match(root, /<AppLayout brand=\{brand\}/);
  assert.match(settings, /<SettingsLayout\b/);
  assert.doesNotMatch(settings, /MobileBrandProvider|screen-backdrop-dark/);
});

test('light auth and startup use the screen backdrop without changing the dark or customised startup layouts', () => {
  function loadLayout(name) {
    return load('../src/features/auth/presentation/components/' + name + '.tsx', (dependency) => {
      if (dependency === 'react-native') return { ...native, StatusBar: 'StatusBar' };
      if (dependency === 'kmlabs.components.reactnative') return { ScreenFrame: 'ScreenFrame' };
      if (dependency.endsWith('/ScreenBackdrop')) return { ScreenBackdrop: 'AppBackdrop' };
      throw new Error('Unexpected dependency ' + dependency);
    })[name];
  }
  const auth = loadLayout('AuthScreenLayout');
  const startup = loadLayout('StartupLayout');
  const options = { colors, styles: { screen: { backgroundColor: colors.background } } };
  const light = auth({ ...options, themeMode: 'light' });
  const dark = auth({ ...options, themeMode: 'dark' });
  assert.equal(light.props.backdrop.type, 'AppBackdrop');
  assert.equal(light.props.scrollProps.style.at(-1).backgroundColor, 'transparent');
  assert.equal(dark.props.backdrop, undefined);
  assert.equal(startup({ themeMode: 'light' }).props.backdrop.type, 'AppBackdrop');
  assert.equal(startup({ themeMode: 'dark' }).props.backdrop, undefined);
  assert.equal(startup({ themeMode: 'light', backdrop: 'welcome artwork' }).props.backdrop, 'welcome artwork');
});
