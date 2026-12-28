export type Goal = "LoseWeight" | "MaintainWeight" | "GainMuscle" | "EatBetter";
export type Sex = "Female" | "Male";
export type ActivityLevel = "Sedentary" | "Light" | "Moderate" | "Intense";
export type Restriction = "Lactose" | "Gluten" | "Peanuts" | "Seafood" | "Meat" | "Eggs";
export type PlanBlock = "Underage" | "UnderweightLosingWeight" | "MissingConsent";
export type FoodGroup =
  | "Grain"
  | "Vegetable"
  | "Fruit"
  | "Fat"
  | "Seafood"
  | "Meat"
  | "Dairy"
  | "Drink"
  | "Egg"
  | "Sweet"
  | "Legume"
  | "Nut";
export type FoodUnit = "Gram" | "Milliliter";
export type MealStatus = "Pending" | "Done" | "Skipped";
export type MealOrigin = "Plan" | "OffPlan";
export type SwapScope = "Day" | "Plan";
export type ChatSubject = "Day" | "Proposal";

export interface User {
  name: string;
  email: string;
  hasConsent: boolean;
  consentTextVersion: string;
}

export interface BodyProfile {
  sex: Sex;
  birthDate: string;
  heightCm: number;
  weightKg: number;
  goal: Goal;
  activity: ActivityLevel;
}

export interface ProfileRequest {
  body: BodyProfile;
  restrictions: Restriction[];
  mealsPerDay: number;
}

export interface Macros {
  proteinG: number;
  carbsG: number;
  fatG: number;
}

export interface Nutrition {
  calories: number;
  macros: Macros;
}

export interface Targets extends Nutrition {
  waterMl: number;
}

export interface Profile extends ProfileRequest {
  id: string;
  targets: Targets;
  planBlock: PlanBlock | null;
}

export interface HouseholdMeasure {
  name: string;
  plural: string;
  amount: number;
}

export interface Food {
  code: string;
  name: string;
  group: FoodGroup;
  unit: FoodUnit;
  per100: { calories: number; proteinG: number; carbsG: number; fatG: number };
  measures: HouseholdMeasure[];
}

export interface FoodPortion {
  foodCode: string;
  name: string;
  group: FoodGroup;
  measure: string;
  measureLabel: string;
  quantity: number;
  amount: number;
  unit: FoodUnit;
  nutrition: Nutrition;
}

export interface DraftItem {
  foodCode: string;
  measure: string;
  quantity: number;
}

export interface SwapOption {
  portion: FoodPortion;
  caloriesDifference: number;
}

export interface PlanMeal {
  id: string;
  name: string;
  time: string;
  nutrition: Nutrition;
  items: { id: string; portion: FoodPortion }[];
}

export interface Plan {
  id: string;
  targets: Targets;
  total: Nutrition;
  meals: PlanMeal[];
}

export interface DayItem {
  id: string;
  planned: FoodPortion | null;
  portion: FoodPortion;
  eaten: boolean;
  isInPlan: boolean;
}

export interface DayMeal {
  id: string;
  name: string;
  time: string;
  status: MealStatus;
  origin: MealOrigin;
  nutrition: Nutrition;
  eaten: Nutrition;
  items: DayItem[];
}

export interface Day {
  date: string;
  isToday: boolean;
  targets: Targets;
  total: Nutrition;
  eaten: Nutrition;
  waterMl: number;
  meals: DayMeal[];
}

export interface DaySummary {
  date: string;
  targetCalories: number;
  targetMacros: Macros;
  eaten: Nutrition;
  waterMl: number;
  targetWaterMl: number;
}

export interface SuggestedSwap {
  subject: ChatSubject;
  date: string | null;
  itemId: string;
  original: FoodPortion;
  replacement: FoodPortion;
  caloriesDifference: number;
}

export interface ChatMessage {
  id: string;
  author: "User" | "Assistant";
  text: string;
  suggestedSwap: SuggestedSwap | null;
}
