import { useEffect, useRef, useState } from 'react';
import { SettingRow, SettingsNotice } from 'kmlabs.components.reactnative';
import { Toggle } from '../../../shared/components/Toggle';
import { readChatActivityPreference, saveChatActivityPreference } from '../../chat/services/chatActivityPreference';
import { informationNote, toggleHelp } from './SettingsHelpFormats';

const label = 'Show assistant activity';
const hint = 'Show progress while the assistant prepares a response.';
const information = toggleHelp('assistant activity', 'Choose whether to see what Financial Chat is working on.',
  'Chat shows a brief progress update while the assistant prepares a response.',
  'Chat shows its regular waiting indicator without detailed progress.',
  [informationNote('This device only', 'This preference does not change the final response.')]);

export function ChatActivitySettings() {
  const [value, setValue] = useState<boolean>();
  const [saving, setSaving] = useState(false);
  const [failure, setFailure] = useState('');
  const writing = useRef(false);

  useEffect(() => {
    let active = true;
    void readChatActivityPreference().then((current) => {
      if (active) setValue(current);
    }).catch(() => {
      if (active) setFailure('Couldn’t load this preference.');
    });
    return () => { active = false; };
  }, []);

  const save = async (next: boolean) => {
    if (writing.current) return;
    writing.current = true;
    setSaving(true);
    setFailure('');
    try {
      await saveChatActivityPreference(next);
      setValue(next);
    } catch {
      setFailure('Couldn’t save this preference. Try again.');
    } finally {
      writing.current = false;
      setSaving(false);
    }
  };

  return <>
    <SettingRow label={label} hint={hint} information={information}>
      <Toggle accessibilityLabel={label} value={value === true} disabled={value === undefined || saving}
        onValueChange={(next) => void save(next)} />
    </SettingRow>
    {failure ? <SettingsNotice error text={failure} /> : null}
  </>;
}
