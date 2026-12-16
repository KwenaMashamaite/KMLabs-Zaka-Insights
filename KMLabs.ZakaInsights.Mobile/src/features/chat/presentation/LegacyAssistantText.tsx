import { StyleSheet, Text } from 'react-native';
import { Panel } from '../../../shared/components/Panel';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';

export function LegacyAssistantText({ value }: { value: string }) {
  const { colors } = useAppTheme();
  let inCode = false;
  return <Panel style={styles.block}>
    <Text style={[typography.caption, { color: colors.muted }]}>ZakaInsights</Text>
    {value.split(/\r?\n/).map((line, index) => {
      if (/^\s*```/.test(line)) { inCode = !inCode; return null; }
      const heading = !inCode && line.match(/^\s{0,3}#{1,6}\s+(.+)/);
      const content = heading ? heading[1] : !inCode ? line.replace(/^\s*[-*+]\s+/, '• ') : line;
      return <Text key={index} selectable accessibilityRole={heading ? 'header' : undefined}
        style={[heading ? typography.contentHeading : typography.body, { color: colors.text }, inCode && styles.code]}>
        {inCode ? content || ' ' : content.split(/(\*\*[^*]+\*\*|\*[^*]+\*|`[^`]+`)/).map((segment, i) =>
          segment.startsWith('**') && segment.endsWith('**') && segment.length > 4 ? <Text key={i} style={styles.strong}>{segment.slice(2, -2)}</Text> :
            segment.startsWith('*') && segment.endsWith('*') && segment.length > 2 ? <Text key={i} style={styles.emphasis}>{segment.slice(1, -1)}</Text> :
              segment.startsWith('`') && segment.endsWith('`') && segment.length > 2 ? <Text key={i} style={styles.code}>{segment.slice(1, -1)}</Text> : segment
        )}
      </Text>;
    })}
  </Panel>;
}

const styles = StyleSheet.create({
  block: { gap: spacing.xs }, code: { fontFamily: 'monospace' }, strong: { fontWeight: '700' }, emphasis: { fontStyle: 'italic' },
});
