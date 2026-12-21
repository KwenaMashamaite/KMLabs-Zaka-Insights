import type { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useRef } from 'react';
import { InformationHelp } from 'kmlabs.components.reactnative';
import { StyleSheet, Text, View } from 'react-native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ControlIcon, type ControlIconName } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { Toggle } from '../../../../shared/components/Toggle';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { FeedbackNotice, loadFailureCopy } from '../../../../shared/feedback/FeedbackNotice';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { toggleHelp } from '../../../settings/presentation/SettingsHelpFormats';
import type { TransactionRecord } from '../../models/TransactionApiTypes';
import type { TransactionStackParamList } from '../../models/TransactionNavigation';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { useChangeTransactionCategoryViewModel } from '../../viewmodels/useChangeTransactionCategoryViewModel';
import { ProviderCategorySelector } from '../components/ProviderCategorySelector';
import { TransactionSummaryCard } from '../components/TransactionSummaryCard';
import { useTransactionChanges } from '../TransactionChanges';

interface ChangeTransactionCategoryViewProps {
  client: ITransactionsApiClient;
  navigation: Pick<NativeStackNavigationProp<TransactionStackParamList, 'ChangeCategory'>, 'goBack' | 'addListener'>;
  transaction: TransactionRecord;
  originRouteKey: string;
}

const categoryScopeChoices = {
  existing: {
    label: 'Existing transactions',
    icon: 'history' as const,
    hint: 'Also change the category on matching transactions already imported.',
    information: toggleHelp('matching existing transactions',
      'Choose whether this change applies to matching transactions you’ve already imported.',
      'Saving updates this transaction and any existing transactions that match it.',
      'Other transactions already imported keep their current category.'),
  },
  future: {
    label: 'Future imports',
    icon: 'calendar' as const,
    hint: 'Use this category for matching transactions in future imports.',
    information: toggleHelp('matching future transactions',
      'Choose whether to reuse this category when you import more transactions.',
      'New matching transactions use this category when you import them.',
      'New imports are categorised as usual. This change does not set a rule for future imports.'),
  },
};

export function ChangeTransactionCategoryView({ client, navigation, transaction, originRouteKey }: ChangeTransactionCategoryViewProps) {
  const { colors } = useAppTheme();
  const viewModel = useChangeTransactionCategoryViewModel(client, transaction);
  const { publish } = useTransactionChanges();
  const saving = useRef(false);
  const currentCategory = transaction.categoryOverride || transaction.category || 'Uncategorised';
  const scopeCopy = viewModel.applyToMatching && viewModel.applyToFuture
    ? 'Applies to this transaction, existing matches, and matching future imports.'
    : viewModel.applyToMatching ? 'Applies to this transaction and existing matches.'
      : viewModel.applyToFuture ? 'Applies to this transaction and matching future imports.'
        : 'Only this transaction will change.';

  useEffect(() => navigation.addListener('beforeRemove', (event) => {
    if (saving.current) {
      event.preventDefault();
    }
  }), [navigation]);

  const goBack = () => {
    if (!saving.current) {
      navigation.goBack();
    }
  };

  const save = async () => {
    if (saving.current || !viewModel.canSave) {
      return;
    }
    saving.current = true;
    try {
      const updated = await viewModel.save();
      if (updated) {
        publish(originRouteKey, updated, 'category');
        saving.current = false;
        navigation.goBack();
      }
    } finally {
      saving.current = false;
    }
  };

  return (
    <Screen
      header={<ScreenHeader eyebrow="Transactions" title="Change category" description="Choose where this transaction should be grouped." onBack={goBack} />}
      footer={<ActionButton label="Save category" variant="primary" busy={viewModel.isSaving}
        disabled={!viewModel.canSave} onPress={() => void save()} />}
    >
      <TransactionSummaryCard transaction={transaction} currentCategory={currentCategory} />
      <View style={styles.group}>
        <ProviderCategorySelector
          category={viewModel.category}
          provider={transaction.provider}
          choices={viewModel.categoryChoices}
          disabled={!viewModel.categoriesLoaded || viewModel.isLoadingCategories || Boolean(viewModel.loadFailure) || viewModel.isSaving}
          valueWhenEmpty={viewModel.loadFailure ? 'Categories unavailable'
            : !viewModel.categoriesLoaded ? 'Loading categories…' : 'Select a category'}
          error={viewModel.validationError ?? undefined}
          onChange={viewModel.setCategory}
        />
        {viewModel.loadFailure ? (
          <ErrorState title="Couldn’t load categories" error={viewModel.loadFailure}
            busy={viewModel.isLoadingCategories} onRetry={() => void viewModel.loadCategories()} />
        ) : null}
        {viewModel.categoriesLoaded && !viewModel.isLoadingCategories && !viewModel.loadFailure && viewModel.categoryOptions.length === 0 ? (
          <Text accessibilityLiveRegion="polite" style={[typography.caption, { color: colors.muted }]}>
            No bank or custom categories are available.
          </Text>
        ) : null}
        <View style={styles.scopeHeading}>
          <Text accessibilityRole="header" style={[typography.contentHeading, { color: colors.text }]}>Also apply to</Text>
          <Text style={[typography.caption, { color: colors.muted }]}>Matches are based on the imported description.</Text>
        </View>
        <Panel style={styles.scopeOptions}>
          <CategoryScopeChoice {...categoryScopeChoices.existing} selected={viewModel.applyToMatching} disabled={viewModel.isSaving}
            onChange={(next) => { if (!saving.current) viewModel.setApplyToMatching(next); }} />
          <View style={[styles.divider, { backgroundColor: colors.softBorder }]} />
          <CategoryScopeChoice {...categoryScopeChoices.future} selected={viewModel.applyToFuture} disabled={viewModel.isSaving}
            onChange={(next) => { if (!saving.current) viewModel.setApplyToFuture(next); }} />
        </Panel>
        <View style={styles.scopeNote}>
          <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
            <ControlIcon name="info" size={18} color={colors.informationText} />
          </View>
          <Text accessibilityLiveRegion="polite" style={[typography.body, styles.noteCopy, { color: colors.muted }]}>{scopeCopy}</Text>
        </View>
        {viewModel.saveFailure ? <FeedbackNotice title="Couldn’t save the category" message={loadFailureCopy(viewModel.saveFailure, false)} /> : null}
      </View>
    </Screen>
  );
}

function CategoryScopeChoice({ label, hint, icon, information, selected, disabled, onChange }: {
  label: string;
  hint: string;
  icon: ControlIconName;
  information: ReturnType<typeof toggleHelp>;
  selected: boolean;
  disabled: boolean;
  onChange: (value: boolean) => void;
}) {
  const { colors } = useAppTheme();
  return (
    <View style={styles.scopeRow}>
      <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
        <ControlIcon name={icon} color={colors.informationText} size={24} />
      </View>
      <View style={styles.scopeCopy}>
        <Text style={[typography.contentHeading, styles.scopeLabel, { color: colors.text }]}>{label}</Text>
        <InformationHelp subject={label} document={information} />
      </View>
      <Toggle accessibilityLabel={label} accessibilityHint={hint} value={selected} disabled={disabled} onValueChange={onChange} />
    </View>
  );
}

const styles = StyleSheet.create({
  group: { gap: spacing.sm, marginTop: spacing.md },
  scopeHeading: { marginTop: spacing.sm, gap: spacing.xs },
  scopeOptions: { paddingVertical: spacing.xs },
  scopeRow: { minHeight: 52, flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  scopeCopy: { flex: 1, minWidth: 0, flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center' },
  scopeLabel: { flexShrink: 1 },
  divider: { height: StyleSheet.hairlineWidth },
  scopeNote: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  noteCopy: { flex: 1 },
});
