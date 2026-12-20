import { usePreventRemove } from '@react-navigation/native';
import { useCallback, useEffect, useRef, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { BottomSheet } from '../../../../shared/components/BottomSheet';
import { SheetConfirmationAction } from '../../../../shared/components/ConfirmationActions';
import { TextField } from '../../../../shared/components/TextField';
import { ErrorState } from '../../../../shared/feedback/ErrorState';
import { FeedbackNotice } from '../../../../shared/feedback/FeedbackNotice';
import { LoadingSkeleton } from '../../../../shared/feedback/LoadingSkeleton';
import { useLoadBoundary } from '../../../../shared/feedback/useLoadBoundary';
import { spacing } from '../../../../theme/layoutTokens';
import type { CustomTransactionCategory } from '../../models/CustomTransactionCategory';
import type { TransactionCategoryRuleOptions } from '../../models/TransactionCategoryRuleOptions';
import type { ITransactionsApiClient } from '../../services/ITransactionsApiClient';
import { findCustomCategoryIcon } from '../../viewmodels/customCategoryIconCatalog';
import { suppliedTransactionLabels, transactionLabelFailure, validateTransactionLabel } from '../../viewmodels/transactionLabelRules';
import { GroupingHint, GroupingPickerField } from './GroupingCategoryFields';
import { useCategoryIconPreferences } from '../CategoryIconPreferences';
import { CategoryIconPicker } from './CategoryIconPicker';

interface Props {
  client: ITransactionsApiClient;
  category?: CustomTransactionCategory;
  catalog?: { custom: CustomTransactionCategory[]; options: TransactionCategoryRuleOptions[] };
  onClose: () => void;
  onSaved: (saved: CustomTransactionCategory) => void;
}

const defaultIcon = 'budget';

function inferredIcon(category: CustomTransactionCategory | undefined) {
  if (!category) return defaultIcon;
  if (category.icon) return category.icon;
  const key = category.name.trim().toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
  return findCustomCategoryIcon('custom-' + key)?.key ?? findCustomCategoryIcon(key)?.key ?? defaultIcon;
}

export function CustomCategoryEditor({ client, category, catalog, onClose, onSaved }: Props) {
  const { acceptCustom } = useCategoryIconPreferences();
  const [name, setName] = useState(category?.name ?? '');
  const [initialIcon] = useState(() => inferredIcon(category));
  const [icon, setIcon] = useState(initialIcon);
  const [selecting, setSelecting] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string>();
  const flight = useRef<AbortController | null>(null);
  usePreventRemove(busy, () => {});
  useEffect(() => () => flight.current?.abort(), []);
  const load = useCallback(async (signal: AbortSignal) => {
    const [custom, options] = await Promise.all([client.getCustomCategories(signal), client.getCategoryOptions(signal)]);
    if (!Array.isArray(custom) || !Array.isArray(options)) throw new Error('The category response is incomplete.');
    return { custom, options };
  }, [client]);
  const loaded = useLoadBoundary('custom-category-editor', load, !catalog);
  const choices = catalog ?? loaded.data;
  const problem = choices ? validateTransactionLabel(name, choices.custom,
    suppliedTransactionLabels(choices.options, choices.custom).map((item) => item.name), category?.id) : undefined;
  const changed = !category || name.trim() !== category.name || icon !== initialIcon;
  const canSave = Boolean(choices && !problem && changed);
  function close() {
    if (!flight.current) onClose();
  }

  async function save() {
    if (!canSave || flight.current) return;
    const request = new AbortController();
    flight.current = request;
    setBusy(true);
    setError(undefined);
    try {
      const saved = category
        ? await client.renameCustomCategory(category.id, name.trim(), request.signal, icon !== initialIcon ? icon : undefined)
        : await client.createCustomCategory(name.trim(), request.signal, icon);
      if (!request.signal.aborted) { acceptCustom(saved); onSaved(saved); }
    } catch (failure) {
      if (!request.signal.aborted) setError(transactionLabelFailure(failure, 'save'));
    } finally {
      flight.current = null;
      if (!request.signal.aborted) setBusy(false);
    }
  }

  if (selecting) return <CategoryIconPicker key="custom-icon-picker" value={icon}
    onClose={() => setSelecting(false)} onApply={(selected) => {
      if (selected) setIcon(selected);
      setSelecting(false);
    }} />;

  return <BottomSheet key="custom-category-form" visible dismissible={!busy}
    title={category ? 'Edit custom category' : 'New custom category'} onClose={close}
    footer={<SheetConfirmationAction busy={busy} confirmLabel={category ? 'Save changes' : 'Add category'}
      confirmDisabled={!canSave} onConfirm={() => void save()} />}>
    <View style={styles.stack}>
        <GroupingHint>{category ? 'Changes apply everywhere you use this category, across all your banks.'
          : 'Use this category across all your banks. To assign it, open a transaction and choose Change category.'}</GroupingHint>
        {!choices && !loaded.failure ? <LoadingSkeleton label="Loading category names" rows={1} /> : null}
        {!choices && loaded.failure ? <ErrorState title="Couldn’t load category names" error={loaded.failure}
          busy={loaded.activity !== 'idle'} onRetry={() => void loaded.refresh()} /> : null}
        <TextField label="Category name" placeholder="Enter a name" maxLength={150} value={name}
          disabled={busy} error={name.trim() ? problem : undefined} onChangeText={(value) => { setName(value); setError(undefined); }} />
        <GroupingPickerField label="Icon" value={findCustomCategoryIcon(icon)?.label ?? 'Category'} icon={icon} disabled={busy}
          onPress={() => setSelecting(true)} />
        {error ? <FeedbackNotice title={error} compact /> : null}
    </View>
  </BottomSheet>;
}

const styles = StyleSheet.create({ stack: { gap: spacing.sm } });
