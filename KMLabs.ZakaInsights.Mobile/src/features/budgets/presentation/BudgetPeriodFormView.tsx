import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StatusBar, Text, TextInput, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { Budget } from '../models/Budget';
import { IBudgetsApiClient } from '../services/IBudgetsApiClient';
import { useBudgetPeriodViewModel } from '../viewmodels/useBudgetPeriodViewModel';
import { formatCurrency, formatMonth } from '../viewmodels/budgetFormatting';
import { BudgetStackParamList } from './BudgetNavigation';
import { createBudgetStyles } from './budgetStyles';
import { BudgetConfirmationSheet } from './components/BudgetConfirmationSheet';

interface BudgetPeriodFormViewProps {
  budget?: Budget;
  budgets: Budget[];
  client: IBudgetsApiClient;
  navigation: NativeStackNavigationProp<BudgetStackParamList, 'BudgetPeriodForm'>;
}

export function BudgetPeriodFormView({ budget, budgets, client, navigation }: BudgetPeriodFormViewProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createBudgetStyles(colors);
  const viewModel = useBudgetPeriodViewModel(client, budget, budgets);
  const [saveRequested, setSaveRequested] = useState(false);

  const save = async () => {
    const result = await viewModel.save();
    if (result) {
      navigation.goBack();
    }
  };

  const continueOrSave = () => {
    if (budget) {
      void save();
      return;
    }
    setSaveRequested(true);
    viewModel.continueToConfirmation();
  };

  return <SafeAreaView edges={['top']} style={{ backgroundColor: colors.background, flex: 1 }}><StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} /><View style={{ flex: 1 }}><ScrollView contentContainerStyle={styles.formBody} showsVerticalScrollIndicator={false}><View style={styles.formTitleHeader}><Pressable onPress={() => navigation.goBack()}><Text style={styles.backButton}>←</Text></Pressable><View style={styles.formTitleCopy}><Text style={styles.headerEyebrow}>SALARY</Text><Text style={styles.headerTitle}>{budget ? 'Edit budget period' : 'New budget period'}</Text></View></View><View style={styles.currentPeriod}><View><Text style={styles.currentPeriodLabel}>{budget ? 'Budget month' : 'Created from salary income'}</Text><Text style={styles.currentPeriodCopy}>{budget ? formatMonth(budget.month) : 'A new salary-backed budget period'}</Text></View><Text style={styles.currentPeriodTitle}>{viewModel.fromMonth ? formatMonth(viewModel.fromMonth) : 'Loading…'}</Text></View>{viewModel.error ? <Text style={styles.errorMessage}>{viewModel.error}</Text> : null}{viewModel.isLoadingProposal ? <View style={{ alignItems: 'center', paddingTop: 28 }}><ActivityIndicator color={colors.text} /></View> : <><View style={styles.fieldSection}><Text style={styles.fieldSectionTitle}>BUDGET PERIOD</Text><Field label="Budget amount" keyboardType="decimal-pad" onChangeText={viewModel.setAmount} styles={styles} value={viewModel.amount} /><Field label="Pay day" keyboardType="numeric" onChangeText={viewModel.setPayDay} styles={styles} value={viewModel.payDay} /><View style={styles.infoCard}><Text style={styles.infoTitle}>DEFAULT AMOUNT</Text><Text style={styles.infoCopy}>Your salary income is used as the starting budget amount. You can adjust it before continuing.</Text></View></View><View style={styles.fieldSection}><Text style={styles.fieldSectionTitle}>COVERAGE</Text><View style={styles.fieldRow}><View style={styles.fieldWrap}><Field label="From month" onChangeText={viewModel.setFromMonth} styles={styles} value={viewModel.fromMonth} /></View><View style={styles.fieldWrap}><Field label="Until month" onChangeText={viewModel.setToMonth} styles={styles} value={viewModel.toMonth} /></View></View><Text style={styles.currentPeriodCopy}>Use YYYY-MM-01 for the salary months. A committed period creates its protected unallocated transactions item when the period starts.</Text></View></>}</ScrollView><View style={styles.formFooter}><Pressable onPress={() => navigation.goBack()} style={[styles.formButton, styles.formButtonSecondary]}><Text style={styles.formButtonSecondaryText}>Cancel</Text></Pressable><Pressable disabled={!viewModel.canSave || viewModel.isSaving} onPress={continueOrSave} style={[styles.formButton, styles.formButtonPrimary, !viewModel.canSave && { opacity: 0.45 }]}>{viewModel.isSaving ? <ActivityIndicator animating color={colors.actionText} /> : null}<Text style={styles.formButtonText}>{viewModel.isSaving ? 'Saving…' : budget ? 'Update budget period' : 'Continue'}</Text></Pressable></View></View><BudgetConfirmationSheet busy={viewModel.isSaving} confirmLabel="Confirm and save" copy="Once saved, this period cannot be changed. The unallocated transactions item is created when the period starts." eyebrow="BUDGET PERIOD CONFIRMATION" onCancel={() => { viewModel.closeConfirmation(); setSaveRequested(false); }} onConfirm={() => void save()} summary={[{ label: 'Budget amount', value: formatCurrency(Number(viewModel.amount) || 0) }, { label: 'Pay day', value: viewModel.payDay || '—' }]} title={`Confirm ${viewModel.fromMonth ? formatMonth(viewModel.fromMonth) : 'budget'} budget?`} styles={styles} visible={viewModel.isConfirmationVisible && saveRequested} /></SafeAreaView>;
}

function Field({ keyboardType, label, onChangeText, styles, value }: { keyboardType?: 'decimal-pad' | 'numeric'; label: string; onChangeText: (value: string) => void; styles: ReturnType<typeof createBudgetStyles>; value: string }) {
  return <View><Text style={styles.fieldLabel}>{label}</Text><TextInput keyboardType={keyboardType} onChangeText={onChangeText} placeholder={label} placeholderTextColor="#858585" style={styles.field} value={value} /></View>;
}
