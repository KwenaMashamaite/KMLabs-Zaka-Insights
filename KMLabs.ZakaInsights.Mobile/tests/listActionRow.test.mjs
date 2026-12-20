import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import ts from 'typescript';

async function readActions(file) {
  const source = ts.createSourceFile(file, await readFile(new URL(file, import.meta.url), 'utf8'),
    ts.ScriptTarget.ESNext, true, ts.ScriptKind.TSX);
  const groups = [];
  function visit(node) {
    if (ts.isJsxElement(node) && node.openingElement.tagName.getText(source) === 'ListActionRow') {
      groups.push(node.children.filter(ts.isJsxSelfClosingElement).map((child) => {
        const prop = child.attributes.properties.find((property) => ts.isJsxAttribute(property) && property.name.getText(source) === 'label');
        return prop?.initializer?.text;
      }));
    }
    ts.forEachChild(node, visit);
  }
  visit(source);
  return groups;
}

test('account search and filters share a row separate from the combined credit card', async () => {
  const file = '../src/features/accounts/presentation/AccountsPortfolioView.tsx';
  const view = await readFile(new URL(file, import.meta.url), 'utf8');
  assert.deepEqual(await readActions(file), []);
  assert.match(view, /<AccountsCreditSummaryCard[\s\S]*?<View style=\{\[styles.toolbar[\s\S]*?<SearchField[\s\S]*?<ActionButton icon="filter" label="Filters"/);
});
