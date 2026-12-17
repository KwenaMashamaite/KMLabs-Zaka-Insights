export type RecordReturnTab = 'Chat' | 'More';

export function backFromRecord(
  returnTab: RecordReturnTab | undefined,
  canPopRecord: boolean,
  stackBack: () => void,
  returnTo?: (tab: RecordReturnTab) => void,
) {
  if (!returnTab || !returnTo) {
    stackBack();
    return;
  }
  if (canPopRecord) stackBack();
  returnTo(returnTab);
}
