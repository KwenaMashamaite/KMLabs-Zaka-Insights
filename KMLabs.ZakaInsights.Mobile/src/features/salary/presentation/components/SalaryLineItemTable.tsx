import { Text, View } from 'react-native';
import { Panel } from '../../../../shared/components/Panel';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import type { PaySlipItem } from '../../models/PaySlipItem';
import { SalaryLineItemRow } from './SalaryLineItemRow';

interface SalaryLineItemTableProps {
  items: PaySlipItem[];
  title: string;
}

export function SalaryLineItemTable({ items, title }: SalaryLineItemTableProps) {
  const { colors } = useAppTheme();

  if (!items.length) return <FeedbackNotice title={`No ${title.toLowerCase()} line items`}
    message="This payslip has no line items for this section." tone="info" variant="panel" />;

  return (
    <Panel style={{ gap: spacing.sm }}>
      <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
      <View>
        {items.map((item, index) => (
          <SalaryLineItemRow key={`${item.id}:${index}`} label={item.name} amount={item.amount} divided={index > 0}
            description={item.description !== item.name ? item.description : null} />
        ))}
      </View>
    </Panel>
  );
}
