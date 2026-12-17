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

test('the ledger groups Filters, Sort, Summary and Transaction names in one toolbar', async () => {
  assert.deepEqual(await readActions('../src/features/transactions/presentation/screens/TransactionsLedgerView.tsx'),
    [['Filters', 'Sort', 'Summary', 'Transaction names']]);
});

test('account filters and combined credit utilisation share the list toolbar', async () => {
  assert.deepEqual(await readActions('../src/features/accounts/presentation/AccountsPortfolioView.tsx'),
    [['Filters', 'Combined credit utilisation']]);
});
