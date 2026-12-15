import { useState } from 'react';
import { StyleSheet, Text, View } from 'react-native';
import { ConfirmationSheet } from '../../../../shared/components/ConfirmationSheet';
import { SearchField } from '../../../../shared/components/SearchField';
import { SelectablePanel } from '../../../../shared/components/SelectablePanel';
import { SelectField } from '../../../../shared/components/SelectField';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { filterProviderCategories } from '../../viewmodels/transactionCategoryOperations';

interface ProviderCategorySelectorProps {
  provider: string;
  label?: string;
  options: readonly string[];
  category?: string;
  disabled: boolean;
  valueWhenEmpty: string;
  error?: string;
  onChange: (category: string) => void;
}

export function ProviderCategorySelector({
  provider, options, category, disabled, valueWhenEmpty, error, onChange, label = 'New category',
}: ProviderCategorySelectorProps) {
  const { colors } = useAppTheme();
  const [open, setOpen] = useState(false);
  const [search, setSearch] = useState('');
  const [pending, setPending] = useState<string>();
  const visibleOptions = filterProviderCategories(options, search);

  function close() {
    setOpen(false);
    setSearch('');
    setPending(undefined);
  }

  return (
    <>
      <SelectField
        label={label}
        value={category ?? valueWhenEmpty}
        disabled={disabled}
        expanded={open}
        error={error}
        onPress={() => {
          setPending(category);
          setOpen(true);
        }}
      />
      {open ? (
        <ConfirmationSheet
          visible
          title="Provider categories"
          subtitle={`Categories available for ${provider}.`}
          confirmLabel="Use category"
          confirmDisabled={pending === undefined || !options.includes(pending)}
          onCancel={close}
          onConfirm={() => {
            if (pending !== undefined && options.includes(pending)) {
              onChange(pending);
              close();
            }
          }}
        >
          <View style={styles.search}>
            <SearchField placeholder="Search categories" value={search} onChangeText={setSearch} />
          </View>
          {visibleOptions.length === 0 ? (
            <Text accessibilityLiveRegion="polite" style={[typography.body, { color: colors.muted }]}>
              {options.length ? 'No matching categories.' : 'No categories are available for this provider.'}
            </Text>
          ) : visibleOptions.map((option) => (
            <SelectablePanel
              key={option}
              label={option}
              description={provider}
              selected={option === pending}
              onPress={() => setPending(option)}
            />
          ))}
        </ConfirmationSheet>
      ) : null}
    </>
  );
}

const styles = StyleSheet.create({ search: { marginBottom: spacing.sm } });
