import { StyleSheet, View } from 'react-native';
import { SheetAction } from '../../../../shared/components/SheetAction';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { spacing } from '../../../../theme/layoutTokens';
import { UploadOutcome } from '../../models/UploadOutcome';

interface UploadResultsProps {
  results: UploadOutcome[];
  onOpen: (outcome: UploadOutcome) => void;
}

export function UploadResults({ results, onOpen }: UploadResultsProps) {
  const imported = results.filter((result) => result.state === 'imported').length;
  const uncertain = results.filter((result) => result.state === 'uncertain').length;
  const notStarted = results.filter((result) => result.state === 'not-started').length;
  const attention = results.length - imported;
  const title = uncertain ? 'Import interrupted'
    : attention === 0 ? `${imported} ${imported === 1 ? 'file' : 'files'} imported`
    : imported > 0 ? `${imported} imported · ${attention} need attention` : 'No files imported';
  const detail = uncertain ? `${imported} confirmed. Check your records for unconfirmed files before trying again.`
    : notStarted ? `${notStarted} ${notStarted === 1 ? 'file was' : 'files were'} not sent.`
    : attention ? 'Review the selected files before trying again.' : 'The server confirmed every import.';

  return (
    <View style={styles.stack}>
      <FeedbackNotice title={title} message={detail} tone={attention === 0 ? 'success' : imported || uncertain ? 'warning' : 'error'} />
      {results.map((outcome) => (
        <SheetAction key={outcome.key} icon={outcome.state === 'imported' ? 'check' : outcome.state === 'not-started' ? 'receipt' : 'alert'}
          label={outcome.fileName} hint={outcome.state === 'imported' ? 'Imported' : outcome.state === 'uncertain' ? 'Not confirmed'
            : outcome.state === 'not-started' ? 'Not sent' : 'Not imported'} onPress={() => onOpen(outcome)} />
      ))}
    </View>
  );
}

const styles = StyleSheet.create({ stack: { gap: spacing.md } });
