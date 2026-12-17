import type { InformationBlock, InformationDocument } from 'kmlabs.components.reactnative';

export const paragraphSection = (title: string, text: string): InformationBlock => ({
  type: 'section', title, paragraphs: [text],
});

export const informationNote = (title: string, text: string): InformationBlock => ({
  type: 'note', title, text,
});

export function toggleHelp(
  name: string,
  introduction: string,
  on: string,
  off: string,
  details: readonly InformationBlock[] = [],
): InformationDocument {
  return {
    title: 'About ' + name, introduction,
    blocks: [paragraphSection('When this setting is on', on), paragraphSection('When this setting is off', off), ...details],
  };
}
