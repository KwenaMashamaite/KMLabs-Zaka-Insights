import type { ImageSourcePropType } from 'react-native';
import type { FeatureGuideId } from '../viewmodels/featureGuides';

export const guideArtwork: Record<FeatureGuideId, ImageSourcePropType> = {
  uploads: require('../../../../assets/about/uploads.webp'),
  home: require('../../../../assets/about/home.webp'),
  transactions: require('../../../../assets/about/transactions.webp'),
  accounts: require('../../../../assets/about/accounts.webp'),
  insights: require('../../../../assets/about/insights.webp'),
  budgets: require('../../../../assets/about/budgets.webp'),
  savings: require('../../../../assets/intro-budget-jar.webp'),
  salary: require('../../../../assets/about/salary.webp'),
  benefits: require('../../../../assets/about/benefits.webp'),
  loans: require('../../../../assets/about/loans.webp'),
  chat: require('../../../../assets/about/chat.webp'),
  reports: require('../../../../assets/about/reports.webp'),
  documents: require('../../../../assets/about/documents.webp'),
  settings: require('../../../../assets/about/settings.webp'),
  profile: require('../../../../assets/about/profile.webp'),
};
