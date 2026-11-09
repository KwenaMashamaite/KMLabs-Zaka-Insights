import type { ComponentType } from "react";
import type { SvgIconProps } from "@mui/material/SvgIcon";
import AccountBalance from "@mui/icons-material/AccountBalanceRounded";
import Assignment from "@mui/icons-material/AssignmentRounded";
import BeachAccess from "@mui/icons-material/BeachAccessRounded";
import Bolt from "@mui/icons-material/BoltRounded";
import Category from "@mui/icons-material/CategoryRounded";
import Checkroom from "@mui/icons-material/CheckroomRounded";
import ChildCare from "@mui/icons-material/ChildCareRounded";
import CleaningServices from "@mui/icons-material/CleaningServicesRounded";
import Cloud from "@mui/icons-material/CloudRounded";
import ContentCut from "@mui/icons-material/ContentCutRounded";
import CreditCard from "@mui/icons-material/CreditCardRounded";
import DirectionsBus from "@mui/icons-material/DirectionsBusRounded";
import DirectionsCar from "@mui/icons-material/DirectionsCarRounded";
import ElectricalServices from "@mui/icons-material/ElectricalServicesRounded";
import FamilyRestroom from "@mui/icons-material/FamilyRestroomRounded";
import Fastfood from "@mui/icons-material/FastfoodRounded";
import Favorite from "@mui/icons-material/FavoriteRounded";
import FitnessCenter from "@mui/icons-material/FitnessCenterRounded";
import Flight from "@mui/icons-material/FlightRounded";
import Handyman from "@mui/icons-material/HandymanRounded";
import Home from "@mui/icons-material/HomeRounded";
import Hotel from "@mui/icons-material/HotelRounded";
import House from "@mui/icons-material/HouseRounded";
import LaptopMac from "@mui/icons-material/LaptopMacRounded";
import LocalAtm from "@mui/icons-material/LocalAtmRounded";
import LocalCafe from "@mui/icons-material/LocalCafeRounded";
import LocalGasStation from "@mui/icons-material/LocalGasStationRounded";
import LocalGroceryStore from "@mui/icons-material/LocalGroceryStoreRounded";
import LocalParking from "@mui/icons-material/LocalParkingRounded";
import MedicalServices from "@mui/icons-material/MedicalServicesRounded";
import Movie from "@mui/icons-material/MovieRounded";
import MusicNote from "@mui/icons-material/MusicNoteRounded";
import Paid from "@mui/icons-material/PaidRounded";
import Payments from "@mui/icons-material/PaymentsRounded";
import Pets from "@mui/icons-material/PetsRounded";
import PhoneIphone from "@mui/icons-material/PhoneIphoneRounded";
import ReceiptLong from "@mui/icons-material/ReceiptLongRounded";
import RequestQuote from "@mui/icons-material/RequestQuoteRounded";
import Restaurant from "@mui/icons-material/RestaurantRounded";
import Savings from "@mui/icons-material/SavingsRounded";
import School from "@mui/icons-material/SchoolRounded";
import Shield from "@mui/icons-material/ShieldRounded";
import ShoppingBag from "@mui/icons-material/ShoppingBagRounded";
import Spa from "@mui/icons-material/SpaRounded";
import SportsEsports from "@mui/icons-material/SportsEsportsRounded";
import Storefront from "@mui/icons-material/StorefrontRounded";
import Subscriptions from "@mui/icons-material/SubscriptionsRounded";
import Train from "@mui/icons-material/TrainRounded";
import TrendingUp from "@mui/icons-material/TrendingUpRounded";
import VolunteerActivism from "@mui/icons-material/VolunteerActivismRounded";
import Wallet from "@mui/icons-material/WalletRounded";
import WaterDrop from "@mui/icons-material/WaterDropRounded";
import Wifi from "@mui/icons-material/WifiRounded";
import Work from "@mui/icons-material/WorkRounded";

const icons: Record<string, ComponentType<SvgIconProps>> = {
  atm: LocalAtm, bank: AccountBalance, bus: DirectionsBus, card: CreditCard,
  category: Category, charity: VolunteerActivism, childcare: ChildCare,
  cleaning: CleaningServices, clothes: Checkroom, cloud: Cloud, coffee: LocalCafe,
  debt: RequestQuote, electricity: ElectricalServices, entertainment: Movie,
  family: FamilyRestroom, "fast-food": Fastfood, fitness: FitnessCenter,
  flight: Flight, fuel: LocalGasStation, games: SportsEsports, gifts: ShoppingBag,
  groceries: LocalGroceryStore, hair: ContentCut, health: MedicalServices,
  heart: Favorite, holiday: BeachAccess, home: Home, income: TrendingUp,
  insurance: Shield, laptop: LaptopMac, music: MusicNote, parking: LocalParking,
  payments: Payments, "personal-care": Spa, pets: Pets, phone: PhoneIphone,
  receipt: ReceiptLong, rent: House, repairs: Handyman, restaurant: Restaurant,
  savings: Savings, school: School, shopping: ShoppingBag, store: Storefront,
  subscriptions: Subscriptions, tax: Assignment, train: Train, transport: DirectionsCar,
  "travel-stay": Hotel, utilities: Bolt, wallet: Wallet, water: WaterDrop, wifi: Wifi,
  work: Work, cash: Paid,
};

export function CategoryIcon({ icon }: { readonly icon?: string | null }) {
  const Icon = icons[icon || "category"] ?? Category;
  return <Icon aria-hidden="true" focusable="false" />;
}
