import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';

const file = (path) => new URL('../src/' + path, import.meta.url);
const jsx = (type, props) => ({ type, props });
const compile = (url, resolve) => {
  const output = {};
  const { outputText } = ts.transpileModule(readFileSync(url, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
  });
  new Function('require', 'exports', outputText)(resolve, output);
  return output;
};

const catalog = file('features/budgets/viewmodels/budgetIconCatalog.ts');
const budgetCatalog = compile(catalog, (path) => {
  assert.ok(existsSync(new URL(path, catalog)), path);
  return path.split('/').at(-1);
});

const { findBudgetIcon } = budgetCatalog;
const customCatalog = file('features/transactions/viewmodels/customCategoryIconCatalog.ts');
const customCategoryIconCatalog = compile(customCatalog, (path) => {
  if (path.endsWith('budgetIconCatalog')) return budgetCatalog;
  assert.ok(existsSync(new URL(path, customCatalog)), path);
  return path.split('/').at(-1);
});

for (const mode of ['light', 'dark']) {
  test(mode + ' category badge uses bundled category art or the generic tag without changing the label', () => {
    const colors = getAppColors(mode);
    const { TransactionCategoryBadge: render, TransactionCategoryArtwork } = compile(file('features/transactions/presentation/components/TransactionCategoryBadge.tsx'), (path) => {
      const modules = {
        'react/jsx-runtime': { jsx, jsxs: jsx },
        'react-native': { StyleSheet: { create: (styles) => styles }, View: 'View', Text: 'Text', Image: 'Image' },
        AppArtwork: { AppArtwork: 'AppArtwork' },
        CategoryIconPreferences: { useCategoryIconPreferences: () => ({ iconFor: (category) => category === 'Preferred category' ? 'custom-car-wash' : undefined }) },
        AppThemeProvider: { useAppTheme: () => ({ colors }) },
        layoutTokens: { radius: {}, spacing: {}, typography: {} },
        budgetIconCatalog: { findBudgetIcon },
        customCategoryIconCatalog,
      };
      return modules[path] ?? modules[path.split('/').at(-1)];
    });
    assert.equal(TransactionCategoryArtwork({ category: 'Custom label', icon: 'clothes' }).props.source, 'clothing.webp');
    const sprite = TransactionCategoryArtwork({ category: 'My car', icon: 'custom-car-wash', size: 20 });
    assert.equal(sprite.props.style.overflow, 'hidden');
    assert.deepEqual(sprite.props.children.props.style, { position: 'absolute', width: 80, height: 80, left: -20, top: -40 });
    for (const option of customCategoryIconCatalog.customCategoryIcons) {
      const artwork = TransactionCategoryArtwork({ category: 'Transfer', icon: option.key, size: 20 });
      if (option.sprite) {
        assert.equal(artwork.type, 'View', option.key);
        const image = artwork.props.children;
        assert.equal(image.props.source, option.source, option.key);
        assert.equal(image.props.style.left, -option.sprite.column * 20, option.key);
        assert.equal(image.props.style.top, -option.sprite.row * 20, option.key);
      } else {
        assert.equal(artwork.type, 'Image', option.key);
        assert.equal(artwork.props.source, option.source, option.key);
      }
    }
    assert.equal(TransactionCategoryArtwork({ category: 'Unrecognised label', icon: 'unknown-icon' }).props.name, 'category');
    const preferred = render({ category: 'Preferred category' });
    assert.equal(preferred.props.children[0].props.icon, 'custom-car-wash');
    for (const [label, expected] of [
      ['Fees', 'bank-fees.webp'], ['Home Support', 'home.webp'], ['Cellphone', 'phone.webp'],
      ['E‑hailing', 'ride-hailing.webp'], ['Public Transport', 'public-transport.webp'],
      ['Takeaways', 'takeaways.webp'], ['Salary', 'income.webp'], ['Car Ownership', 'car-maintenance.webp'], ['Account Payment Received', 'receipt'], ['Transfer', 'transfer'], ['Debit Order', 'receipt'],
      ['My custom category', 'category'], ['Uncategorised', 'tag.webp'], ['', 'tag.webp'],
    ]) {
      const badge = render({ category: label });
      const [icon, text] = badge.props.children;
      const artwork = TransactionCategoryArtwork(icon.props);
      assert.equal(artwork.props.source ?? artwork.props.name, expected);
      assert.equal(text.props.children, label || 'Uncategorised');
      assert.equal(badge.props.style[1].backgroundColor, colors.informationSurface);
      assert.equal(text.props.style[1].color, colors.informationText);
    }
  });
}
