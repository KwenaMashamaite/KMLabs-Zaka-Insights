import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useEffect, useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { ContentTabs, IconButton } from 'kmlabs.components.reactnative';
import { useWorkspacePosition } from '../../../../application/navigation/useWorkspacePosition';
import { AppArtwork } from '../../../../shared/components/AppArtwork';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { Panel } from '../../../../shared/components/Panel';
import { Screen } from '../../../../shared/components/Screen';
import { ScreenHeader } from '../../../../shared/components/ScreenHeader';
import { PanelTabs } from '../../../../shared/components/PanelTabs';
import { TextField } from '../../../../shared/components/TextField';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadBoundary } from '../../../../shared/feedback/LoadBoundary';
import { useLoadRefreshControl } from '../../../../shared/feedback/useLoadRefreshControl';
import { useSessionInteraction } from '../../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { TransactionStackParamList } from '../../models/TransactionNavigation';
import { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { allCategoryPeriod, formatCategoryPeriod } from '../../viewmodels/derivedCategoryData';
import { useDerivedCategoriesViewModel } from '../../viewmodels/useDerivedCategoriesViewModel';
import { categoryWorkspaceTabs, categorySubpanels } from '../components/TransactionTabs';
import { GroupingChoiceRow } from '../components/GroupingCategoryFields';
import { CustomCategoryEditor } from '../components/CustomCategoryEditor';
import { useCategoryIconPreferences } from '../CategoryIconPreferences';
import { TransactionCategoryListCard } from '../components/TransactionCategoryListCard';

interface DerivedCategoriesViewProps {
  client: ITransactionsApiClient;
  navigation: NativeStackNavigationProp<TransactionStackParamList, 'DerivedCategories'>;
  initialMonth?: string;
}

const sources = [
  { value: 'bank', label: 'Bank categories', renderIcon: (_color: string, size: number) => <AppArtwork name="accounts" size={size} /> },
  { value: 'custom', label: 'Custom categories', renderIcon: (_color: string, size: number) => <AppArtwork name="category" size={size} /> },
] as const;

export function DerivedCategoriesView({ client, navigation, initialMonth }: DerivedCategoriesViewProps) {
  const { colors } = useAppTheme();
  const recordInteraction = useSessionInteraction();
  const viewModel = useDerivedCategoriesViewModel(client, initialMonth);
  const [source, setSource] = useWorkspacePosition<'bank' | 'custom'>('transactionCategorySource', 'bank');
  const [bankSearchVisible, setBankSearchVisible] = useWorkspacePosition('bankCategorySearchVisible', false);
  const [bankSearch, setBankSearch] = useWorkspacePosition('bankCategorySearch', '');
  const [customSearch, setCustomSearch] = useWorkspacePosition('customCategorySearch', '');
  const [periodOpen, setPeriodOpen] = useState(false);
  const [pendingMonth, setPendingMonth] = useState<string>();
  const [adding, setAdding] = useState(false);
  const { state, month, months, items } = viewModel;
  const { acceptSnapshot } = useCategoryIconPreferences();
  useEffect(() => { if (state.data) acceptSnapshot(state.data.bankIcons, state.data.custom); }, [state.data, acceptSnapshot]);
  const search = source === 'custom' ? customSearch : bankSearch;
  const setSearch = source === 'custom' ? setCustomSearch : setBankSearch;
  const shown = items[source].filter((item) => item.name.toLowerCase().includes(search.trim().toLowerCase()));
  const refresh = () => { void state.refresh(); };
  const refreshControl = useLoadRefreshControl(state.activity, refresh);
  const closePeriod = () => { setPeriodOpen(false); setPendingMonth(undefined); };

  return (
    <Screen backdrop="home" edges={['top', 'left', 'right']} refreshControl={refreshControl}
      header={<ScreenHeader title="Categories" description="Organise transactions and budgets with categories." />}>
      <View style={styles.stack}>
        <PanelTabs label="Transaction views" options={categoryWorkspaceTabs} value="categories" onChange={(value) => {
          if (value === 'ledger') navigation.replace('Ledger');
        }} />
        <PanelTabs level="nested" label="Category views" options={categorySubpanels} value="derived" onChange={(value) => {
          if (value === 'managed') navigation.replace('TransactionCategories', { month: month === allCategoryPeriod ? undefined : month });
          if (value === 'importRules') navigation.replace('FutureOverrides', { month });
        }} />
        <ContentTabs accessibilityLabel="Transaction category source" options={sources} value={source} onChange={setSource}
          panelColor={colors.informationSurface}>
          <View style={styles.hint}>
            <ControlIcon name="info" color={colors.informationText} size={18} />
            <Text style={[typography.body, styles.copy, { color: colors.informationText }]}>{source === 'custom'
              ? 'Create a category once and use it across all your banks. For example, assign Car Wash to payments from both Capitec and Discovery.'
              : 'Your bank assigns these categories on import. You can choose their icons and change a transaction’s category, but you can’t rename a bank category.'}</Text>
          </View>
        </ContentTabs>
        <View style={styles.row}>
          <Pressable accessibilityRole="button" accessibilityLabel={'Choose a period, ' + (month ? formatCategoryPeriod(month) : 'Choose period')}
            accessibilityState={{ disabled: !state.data, expanded: periodOpen }} disabled={!state.data}
            onPress={() => { recordInteraction(); setPendingMonth(month); setPeriodOpen(true); }}
            style={({ pressed }) => [styles.copy, pressed && styles.pressed]}>
            <Panel style={styles.selector}>
              <ControlIcon name="calendar" color={colors.muted} size={26} />
              <Text style={[typography.body, styles.copy, { color: colors.text }]}>{month ? formatCategoryPeriod(month) : 'Choose period'}</Text>
              <ControlIcon name="chevron-down" color={colors.muted} size={18} />
            </Panel>
          </Pressable>
          {source === 'custom' ? <ActionButton label="Add" icon="plus" disabled={!state.data} onPress={() => setAdding(true)} />
            : <IconButton accessibilityLabel={bankSearchVisible ? 'Hide category search' : 'Search bank categories'} appearance="compact"
              renderIcon={(color, size) => <ControlIcon name="search" color={color} size={size} />} active={bankSearchVisible}
              onPress={() => { recordInteraction(); setBankSearchVisible(!bankSearchVisible); if (bankSearchVisible) setBankSearch(''); }} />}
        </View>
        {source === 'custom' || bankSearchVisible ? <TextField leadingIcon="search" accessibilityLabel={source === 'custom' ? 'Search custom categories' : 'Search bank categories'}
          placeholder={source === 'custom' ? 'Search custom categories' : 'Search bank categories'} autoCapitalize="none" autoCorrect={false}
          value={search} onChangeText={setSearch} trailing={search ? <IconButton accessibilityLabel="Clear category search" appearance="compact"
            icon="close" onPress={() => { recordInteraction(); setSearch(''); }} /> : undefined} /> : null}
        {source === 'bank' && state.data && state.data.bankIcons === undefined ? <FeedbackNotice
          title="Couldn’t refresh bank category icons" tone="info" compact actionLabel="Try again" onAction={refresh} /> : null}
        <LoadBoundary state={state} loadingLabel="Loading transaction categories" failureTitle="Couldn’t load categories"
          empty={shown.length === 0} emptyTitle={search.trim() ? 'No matching categories' : source === 'custom' ? 'No custom categories in this period' : 'No bank categories in this period'}
          emptyMessage={search.trim() ? 'Try another category name.' : source === 'custom'
            ? month === allCategoryPeriod ? 'Add your own category to use across banks.' : 'Choose All time to see categories you haven’t used this month.'
            : 'Categories appear after transactions are imported.'}
          onRetry={refresh}>
          <View style={styles.rows}>
            {shown.map((item) => <TransactionCategoryListCard key={item.custom ? 'custom-' + item.custom.id : item.name.toLowerCase()} item={item}
              onPress={() => { if (month) navigation.navigate('CategoryBreakdown', {
                category: item.name, month, customCategory: item.custom, bankIcon: item.bankIcon, matches: item.custom ? undefined : item.matches,
              }); }} />)}
          </View>
        </LoadBoundary>
      </View>
      {periodOpen ? <ConfirmationSheet visible title="Choose a period" confirmLabel="Apply"
        confirmDisabled={!pendingMonth} onCancel={closePeriod} onConfirm={() => {
          if (pendingMonth && (pendingMonth === allCategoryPeriod || months.includes(pendingMonth))) {
            if (pendingMonth !== month) viewModel.selectMonth(pendingMonth);
            closePeriod();
          }
        }}>
        <View style={styles.stack}>
          <GroupingChoiceRow option={{ value: allCategoryPeriod, label: 'All time', hint: 'See every category, including those you haven’t used.', controlIcon: 'calendar' }}
            selected={pendingMonth === allCategoryPeriod} onPress={() => setPendingMonth(allCategoryPeriod)} />
          {months.length > 0 ? <Text accessibilityRole="header" style={[typography.caption, { color: colors.muted, fontWeight: '700' }]}>By month</Text> : null}
          {months.map((option) => <GroupingChoiceRow key={option} option={{ value: option, label: formatCategoryPeriod(option), controlIcon: 'calendar' }}
            selected={pendingMonth === option} onPress={() => setPendingMonth(option)} />)}
        </View>
      </ConfirmationSheet> : null}
      {adding && state.data ? <CustomCategoryEditor client={client} catalog={state.data}
        onClose={() => setAdding(false)} onSaved={() => {
          setAdding(false);
          setCustomSearch('');
          if (month !== allCategoryPeriod) viewModel.selectMonth(allCategoryPeriod);
          else refresh();
        }} /> : null}
    </Screen>
  );
}

const styles = StyleSheet.create({
  stack: { gap: spacing.md },
  rows: { gap: spacing.sm },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  selector: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  hint: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.xs },
  copy: { flex: 1, minWidth: 0 },
  pressed: { opacity: 0.78 },
});
