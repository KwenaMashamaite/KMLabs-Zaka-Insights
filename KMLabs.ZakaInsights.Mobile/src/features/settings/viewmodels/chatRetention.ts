import type { SettingsEditorDefinition } from '../models/SettingsEditorDefinition';

export const chatRetentionPreferences = {
  title: 'Chat history', description: 'Manage how long saved AI conversations are kept', path: 'ai',
  notice: ['Retention is measured from the last activity.', 'Shortening it can remove chats older than the new limit.'],
  locked: (values) => values.persistentChatHistoryEnabled === true ? undefined
    : 'Persistent chat history is off. New conversations won’t appear in saved history. This doesn’t confirm deletion of older conversations.',
  fields: [
    { key: 'chatHistoryRetentionPeriod', label: 'Keep chat history', kind: 'choice', choices: [
      { value: 0, label: 'Until I delete it', aliases: ['Never'] },
      { value: 1, label: '24 hours', aliases: ['TwentyFourHours'] },
      { value: 2, label: '1 week', aliases: ['OneWeek'] },
      { value: 3, label: '1 month', aliases: ['OneMonth'] },
    ] },
  ],
} satisfies SettingsEditorDefinition;
