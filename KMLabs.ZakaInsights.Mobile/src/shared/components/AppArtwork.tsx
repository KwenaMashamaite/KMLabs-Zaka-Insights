import { Image, type ImageSourcePropType } from 'react-native';

const artwork = {
  home: require('../../../assets/about/home.webp'),
  chat: require('../../../assets/about/chat.webp'),
  transactions: require('../../../assets/about/transactions.webp'),
  budgets: require('../../../assets/about/budgets.webp'),
  more: require('../../../assets/feature-icons/more.webp'),
  about: require('../../../assets/feature-icons/about.webp'),
  signout: require('../../../assets/feature-icons/sign-out.webp'),
  salary: require('../../../assets/about/salary.webp'),
  uploads: require('../../../assets/about/uploads.webp'),
  insights: require('../../../assets/about/insights.webp'),
  savings: require('../../../assets/intro-budget-jar.webp'),
  reports: require('../../../assets/about/reports.webp'),
  documents: require('../../../assets/about/documents.webp'),
  accounts: require('../../../assets/about/accounts.webp'),
  loans: require('../../../assets/about/loans.webp'),
  fuel: require('../../../assets/budget-icons/fuel.webp'),
  bankFees: require('../../../assets/budget-icons/bank-fees.webp'),
  moneyIn: require('../../../assets/budget-icons/income.webp'),
  moneyOut: require('../../../assets/budget-icons/shopping.webp'),
  balance: require('../../../assets/budget-icons/savings.webp'),
  vehicle: require('../../../assets/budget-icons/car-maintenance.webp'),
  carFinance: require('../../../assets/budget-icons/car-payment.webp'),
  creditCard: require('../../../assets/about/credit-card.webp'),
  profile: require('../../../assets/about/profile.webp'),
  settings: require('../../../assets/about/settings.webp'),
  preferences: require('../../../assets/about/settings.webp'),
  category: require('../../../assets/about/tag.webp'),
  transfer: require('../../../assets/about/transfer.webp'),
  search: require('../../../assets/about/search.webp'),
  filter: require('../../../assets/feature-icons/filter.webp'),
  sort: require('../../../assets/feature-icons/sort.webp'),
  microphone: require('../../../assets/feature-icons/microphone.webp'),
  split: require('../../../assets/feature-icons/split.webp'),
  lock: require('../../../assets/feature-icons/lock.webp'),
  inbox: require('../../../assets/feature-icons/inbox.webp'),
  receipt: require('../../../assets/feature-icons/receipt.webp'),
  edit: require('../../../assets/feature-icons/edit.webp'),
  refresh: require('../../../assets/feature-icons/refresh.webp'),
  history: require('../../../assets/feature-icons/history.webp'),
  calendar: require('../../../assets/feature-icons/calendar.webp'),
  chart: require('../../../assets/feature-icons/chart.webp'),
  wallet: require('../../../assets/feature-icons/wallet.webp'),
  mail: require('../../../assets/feature-icons/mail.webp'),
} satisfies Record<string, ImageSourcePropType>;

export type AppArtworkName = keyof typeof artwork;

export function AppArtwork({ name, size }: { name: AppArtworkName; size: number }) {
  return <Image accessible={false} accessibilityElementsHidden importantForAccessibility="no"
    source={artwork[name]} resizeMode="contain" style={{ width: size, height: size, flexShrink: 0 }} />;
}
