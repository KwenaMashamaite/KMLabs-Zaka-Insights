import { readFileSync } from 'node:fs';
import assert from 'node:assert/strict';
import test from 'node:test';
const source = (path) => readFileSync(new URL('../src/features/documents/' + path, import.meta.url), 'utf8');
test('library links storage guidance to tabs and groups documents before rendering action sheet', () => {
  const view = source('presentation/DocumentLibraryView.tsx');
  assert.match(view, /panel: value === group && notice/);
  assert.match(view, /groupDocumentLibrary\(results, group\)/);
  assert.match(view, /<DocumentActionSheet document=\{selected\}/);
  assert.doesNotMatch(view, /Download \/ share|Open PDF/);
});
test('document sheet verifies access and exact identity, then uses genuine save rather than share', () => {
  const view = source('presentation/DocumentActionSheet.tsx');
  assert.match(view, /readProtectedDocument\(passwordClient/);
  assert.match(view, /item\.id === document\.id && item\.isStored === document\.isStored/);
  assert.match(view, /downloadNativePdf\(bytes, fileName, false\)/);
  assert.match(view, /Preview PDF/);
  assert.match(view, /Download PDF/);
  assert.doesNotMatch(view, /Download \/ share/);
  assert.match(source('services/nativePdfActions.ts'), /if \(!allowShareFallback\) return 'unavailable'/);
  assert.match(source('presentation/LibraryPdfView.tsx'), /<ProtectedPdfView downloadOnly/);
});
test('email option only appears for a verified budget route, with a distinct confirmation stage', () => {
  const sheet = source('presentation/DocumentActionSheet.tsx');
  const email = source('presentation/BudgetReportEmailAction.tsx');
  assert.match(email, /document && !selectedBudgetEmailPath\(document\)/);
  assert.match(sheet, /if \(email\.confirm\) return <BudgetReportEmailConfirmation/);
  assert.match(email, /Email me the report/);
  assert.match(email, /This won’t add a PDF to Documents/);
});
