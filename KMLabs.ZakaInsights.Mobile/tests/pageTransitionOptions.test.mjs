import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import { pageTransitionOptions } from '../src/shared/motion/pageTransitionOptions.ts';

test('page transitions fade in the app and respect the system Reduce Motion preference', () => {
  assert.deepEqual(pageTransitionOptions(false), { headerShown: false, animation: 'fade' });
  assert.deepEqual(pageTransitionOptions(true), { headerShown: false, animation: 'none' });
});

test('every native page stack uses the same options with its live Reduce Motion setting', async () => {
  const stacks = [
  "../src/application/navigation/RootNavigator.tsx",
  "../src/features/auth/presentation/AuthNavigator.tsx",
  "../src/features/budgets/presentation/BudgetNavigator.tsx",
  "../src/features/more/presentation/MoreNavigator.tsx",
  "../src/features/salary/presentation/SalaryNavigator.tsx",
  "../src/features/savings/presentation/SavingsNavigator.tsx",
  "../src/features/transactions/presentation/TransactionsNavigator.tsx"
];
  assert.equal(stacks.length, 7);
  for (const path of stacks) {
    const source = await readFile(new URL(path, import.meta.url), 'utf8');
    assert.match(source, /const reducedMotion = useReducedMotion\(\)/, path);
    assert.match(source, /screenOptions=\{pageTransitionOptions\(reducedMotion\)\}/, path);
    assert.doesNotMatch(source, /animation:\s*.*slide_from_right/, path);
  }
});
