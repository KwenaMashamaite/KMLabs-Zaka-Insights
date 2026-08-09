import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StatusBar, Text, TextInput, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { SalaryHistoryPeriod } from '../models/SalaryApiTypes';
import { ISalaryApiClient } from '../services/ISalaryApiClient';
import { SalaryStackParamList } from './SalaryNavigation';
import { SalaryChoiceSheet } from './components/SalaryChoiceSheet';
import { SalaryHistoryChart } from './components/SalaryHistoryChart';
import { SalaryProviderSheet } from './components/SalaryProviderSheet';
import { SalaryWorkspaceTabs } from './components/SalaryWorkspaceTabs';
import { createSalaryStyles } from './salaryStyles';
import { salaryHistoryMetrics, salaryHistoryPeriods, useSalaryHistoryViewModel } from '../viewmodels/useSalaryHistoryViewModel';

interface SalaryHistoryViewProps {
  client: ISalaryApiClient;
  navigation: NativeStackNavigationProp<SalaryStackParamList, 'History'>;
}

export function SalaryHistoryView({ client, navigation }: SalaryHistoryViewProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createSalaryStyles(colors);
  const viewModel = useSalaryHistoryViewModel(client);
  const [providerSheetVisible, setProviderSheetVisible] = useState(false);
  const [periodSheetVisible, setPeriodSheetVisible] = useState(false);

  return (
    <SafeAreaView edges={['top']} style={{ backgroundColor: colors.background, flex: 1 }}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <View style={{ backgroundColor: colors.background, flex: 1 }}>
        <View style={styles.header}>
          <View><Text style={styles.headerEyebrow}>SALARY</Text><Text style={styles.headerTitle}>Salary history</Text></View>
          <Pressable accessibilityRole="button" onPress={() => setProviderSheetVisible(true)} style={styles.providerButton}><Text style={styles.providerButtonText}>{viewModel.selectedProvider === 'All' ? 'All providers' : viewModel.selectedProvider}</Text><Text style={styles.providerChevron}>⌄</Text></Pressable>
        </View>
        <SalaryWorkspaceTabs active="history" onChange={(value) => { if (value === 'payslips') navigation.replace('Payslips'); }} styles={styles} />
        {viewModel.error ? <Text style={styles.errorMessage}>{viewModel.error}</Text> : null}
        {viewModel.isLoading ? <View style={{ alignItems: 'center', paddingTop: 28 }}><ActivityIndicator color={colors.text} /></View> : (
          <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
            <View style={styles.historyFilterRow}>
              <View style={styles.historyFilterTop}>
                <Text style={styles.breakdownControlLabel}>Period</Text>
                <Pressable onPress={() => setPeriodSheetVisible(true)} style={[styles.periodButton, { flex: 1 }]}><Text style={styles.periodButtonText}>{salaryHistoryPeriods.find((option) => option.id === viewModel.period)?.label}</Text><Text style={styles.providerChevron}>⌄</Text></Pressable>
              </View>
              {viewModel.period === 'custom' ? (
                <View style={styles.historyFilterTop}>
                  <View style={styles.dateInputWrap}><Text style={styles.dateInputLabel}>From</Text><TextInput onChangeText={viewModel.setFromDate} placeholder="YYYY-MM-DD" placeholderTextColor={colors.quiet} style={styles.dateInput} value={viewModel.fromDate} /></View>
                  <View style={styles.dateInputWrap}><Text style={styles.dateInputLabel}>To</Text><TextInput onChangeText={viewModel.setToDate} placeholder="YYYY-MM-DD" placeholderTextColor={colors.quiet} style={styles.dateInput} value={viewModel.toDate} /></View>
                </View>
              ) : null}
            </View>
            <View accessibilityLabel="Salary history metric" style={styles.metricTabs}>
              {salaryHistoryMetrics.map((option) => (
                <Pressable key={option.id} onPress={() => viewModel.setMetric(option.id)} style={[styles.metricTab, viewModel.metric === option.id && styles.metricTabActive]}><Text style={[styles.metricTabText, viewModel.metric === option.id && styles.metricTabTextActive]}>{option.label}</Text></Pressable>
              ))}
            </View>
            <SalaryHistoryChart colors={colors} metric={viewModel.metric} points={viewModel.points} styles={styles} summaryLabel={viewModel.summaryLabel} summaryValue={viewModel.summaryValue} />
          </ScrollView>
        )}
      </View>
      <SalaryProviderSheet label="History provider" onClose={() => setProviderSheetVisible(false)} onSelect={viewModel.setSelectedProvider} providers={viewModel.providers} selectedProvider={viewModel.selectedProvider} styles={styles} visible={providerSheetVisible} />
      <SalaryChoiceSheet labelFor={(value) => salaryHistoryPeriods.find((option) => option.id === value)?.label ?? value} onClose={() => setPeriodSheetVisible(false)} onSelect={(value) => viewModel.setPeriod(value as SalaryHistoryPeriod)} options={salaryHistoryPeriods.map((option) => option.id)} selected={viewModel.period} styles={styles} visible={periodSheetVisible} />
    </SafeAreaView>
  );
}
