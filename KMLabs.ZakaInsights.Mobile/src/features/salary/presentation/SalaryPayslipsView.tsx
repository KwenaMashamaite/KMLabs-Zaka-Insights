import { NativeStackNavigationProp } from '@react-navigation/native-stack';
import { useFocusEffect } from '@react-navigation/native';
import { useCallback, useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StatusBar, Text, TextInput, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { SalaryStackParamList } from './SalaryNavigation';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { SalaryProviderSheet } from './components/SalaryProviderSheet';
import { SalaryWorkspaceTabs } from './components/SalaryWorkspaceTabs';
import { createSalaryStyles } from './salaryStyles';
import { formatCurrency, formatSalaryMonth, useSalaryPayslipsViewModel } from '../viewmodels/useSalaryPayslipsViewModel';
import { ISalaryApiClient } from '../services/ISalaryApiClient';

interface SalaryPayslipsViewProps {
  client: ISalaryApiClient;
  navigation: NativeStackNavigationProp<SalaryStackParamList, 'Payslips'>;
}

export function SalaryPayslipsView({ client, navigation }: SalaryPayslipsViewProps) {
  const { colors, themeMode } = useAppTheme();
  const styles = createSalaryStyles(colors);
  const viewModel = useSalaryPayslipsViewModel(client);
  const [providerSheetVisible, setProviderSheetVisible] = useState(false);

  useFocusEffect(useCallback(() => {
    void viewModel.reload();
  }, [viewModel.reload]));

  return (
    <SafeAreaView edges={['top']} style={{ backgroundColor: colors.background, flex: 1 }}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <View style={{ backgroundColor: colors.background, flex: 1 }}>
        <View style={styles.header}>
          <Text style={styles.headerTitle}>Salary</Text>
          <Pressable accessibilityRole="button" onPress={() => setProviderSheetVisible(true)} style={styles.providerButton}>
            <Text style={styles.providerButtonText}>{viewModel.selectedProvider === 'All' ? 'All providers' : viewModel.selectedProvider}</Text>
            <Text style={styles.providerChevron}>⌄</Text>
          </Pressable>
        </View>
        <SalaryWorkspaceTabs active="payslips" onChange={(value) => { if (value === 'history') navigation.replace('History'); }} styles={styles} />
        {viewModel.error ? <Text style={styles.errorMessage}>{viewModel.error}</Text> : null}
        {viewModel.isLoading ? <View style={{ alignItems: 'center', paddingTop: 28 }}><ActivityIndicator color={colors.text} /></View> : (
          <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
            <View style={styles.listToolbar}>
              <View style={styles.searchBox}>
                <Text style={styles.searchIcon}>⌕</Text>
                <TextInput accessibilityLabel="Search payslips" onChangeText={viewModel.setSearch} placeholder="Search payslips" placeholderTextColor={colors.quiet} style={styles.searchInput} value={viewModel.search} />
              </View>
              <Text style={styles.countText}>{viewModel.filteredPaySlips.length} total</Text>
            </View>
            {viewModel.filteredPaySlips.length === 0 ? (
              <View style={styles.emptyPanel}>
                <Text style={styles.emptyTitle}>No payslips found</Text>
                <Text style={styles.emptyCopy}>Import payslips from the uploads page or adjust the filters.</Text>
              </View>
            ) : (
              <View style={styles.list}>
                {viewModel.filteredPaySlips.map((paySlip, index) => (
                  <Pressable key={paySlip.id} onPress={() => navigation.navigate('PayslipDetails', { paySlip })} style={({ pressed }) => [styles.listRow, index === viewModel.filteredPaySlips.length - 1 && styles.listRowLast, pressed && styles.listRowPressed]}>
                    <View style={styles.documentIcon}><Text style={styles.documentIconText}>▤</Text></View>
                    <View style={styles.listRowCopy}><Text style={styles.listRowTitle}>{formatSalaryMonth(paySlip.salaryMonth)}</Text><Text style={styles.listRowProvider}>{paySlip.provider}</Text></View>
                    <View style={styles.listRowAmount}><Text style={styles.listRowAmountLabel}>Nett pay</Text><Text style={styles.listRowAmountValue}>{formatCurrency(paySlip.nettPay)}</Text></View>
                  </Pressable>
                ))}
              </View>
            )}
          </ScrollView>
        )}
      </View>
      <SalaryProviderSheet label="Payslip provider" onClose={() => setProviderSheetVisible(false)} onSelect={viewModel.setSelectedProvider} providers={viewModel.providers} selectedProvider={viewModel.selectedProvider} styles={styles} visible={providerSheetVisible} />
    </SafeAreaView>
  );
}
