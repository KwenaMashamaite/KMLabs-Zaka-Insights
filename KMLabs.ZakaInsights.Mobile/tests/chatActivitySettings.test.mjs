import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';
import ts from 'typescript';

const read = (path) => readFileSync(new URL('../src/features/' + path, import.meta.url), 'utf8');

test('moving assistant activity preserves the device preference, including its off default', async () => {
  const module = { exports: {} };
  const stored = new Map();
  const storage = {
    getItemAsync: async (key) => stored.get(key),
    setItemAsync: async (key, value) => { stored.set(key, value); },
  };
  const source = ts.transpileModule(read('chat/services/chatActivityPreference.ts'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS },
  }).outputText;
  runInNewContext(source, { module, exports: module.exports, require: () => storage });
  assert.equal(await module.exports.readChatActivityPreference(), false);
  stored.set('financial_chat_show_activity', 'true');
  assert.equal(await module.exports.readChatActivityPreference(), true);
  await module.exports.saveChatActivityPreference(false);
  assert.equal(stored.get('financial_chat_show_activity'), 'false');
  assert.equal(await module.exports.readChatActivityPreference(), false);
});

test('the setting lives in AI Chat General and Chat reloads it on focus', () => {
  const chat = read('chat/presentation/FinancialChatView.tsx');
  assert.match(chat, /useFocusEffect\(useCallback\(\(\) => \{\s+let active = true;\s+void readChatActivityPreference\(\)/);
  assert.doesNotMatch(chat, /Show assistant activity/);
  assert.match(read('settings/presentation/SettingsWorkspace.tsx'), /additionalSettings=\{id === 'aiFeatures' \? <ChatActivitySettings/);
  assert.match(read('settings/presentation/ChatActivitySettings.tsx'), /<SettingRow label=\{label\} hint=\{hint\} information=\{information\}>/);
});
