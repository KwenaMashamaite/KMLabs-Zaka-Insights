import { Text, View } from 'react-native';
import { UploadFileResult, UploadMode } from '../../models/UploadApiTypes';
import { UploadStyles } from '../uploadStyles';

interface UploadResultsProps {
  mode: UploadMode;
  results: UploadFileResult[];
  styles: UploadStyles;
}

export function UploadResults({ mode, results, styles }: UploadResultsProps) {
  const importedCount = results.filter((item) => item.success).length;
  const partial = importedCount !== results.length;
  const plural = mode === 'statements' ? 'statements' : mode === 'transactions' ? 'transactions' : 'payslips';
  const title = partial ? `${importedCount} of ${results.length} ${plural} imported` : mode === 'statements' ? `${results.length} ${plural} imported` : mode === 'transactions' ? 'Transactions imported' : 'Payslip imported';
  return <View style={styles.resultsCard}><View style={styles.resultsHeader}><View style={[styles.resultIcon, partial && styles.resultWarning]}><Text style={[styles.resultIconText, partial && styles.resultWarningText]}>{partial ? '!' : '✓'}</Text></View><View style={styles.resultSummaryCopy}><Text style={styles.resultTitle}>{title}</Text><Text style={styles.resultCopy}>{partial ? `${results.length - importedCount} files need attention.` : 'Your records are ready.'}</Text></View></View>{results.map((result, index) => <View key={`${result.fileName}-${index}`} style={[styles.resultRow, index === results.length - 1 && styles.resultRowLast]}><View style={[styles.resultRowIcon, !result.success && styles.resultRowError]}><Text style={[styles.resultRowIconText, !result.success && styles.resultRowErrorText]}>{result.success ? '✓' : '!'}</Text></View><View style={styles.resultRowCopy}><Text numberOfLines={1} style={styles.resultRowName}>{result.fileName}</Text><Text style={styles.resultRowMessage}>{result.message}</Text></View></View>)}</View>;
}
