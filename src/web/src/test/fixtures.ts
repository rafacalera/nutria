import type { Day, DayItem, DayMeal, FoodPortion, Plan, Profile, User } from "../api/types";

const macros = { proteinG: 20, carbsG: 30, fatG: 10 };

export const targets = { calories: 1600, macros: { proteinG: 118, carbsG: 162, fatG: 53 }, waterMl: 2590 };

export const user: User = {
  name: "Ana Souza",
  email: "ana@example.com",
  hasConsent: true,
  consentTextVersion: "2026-12-v1",
};

export const profile: Profile = {
  id: "profile-1",
  body: {
    sex: "Female",
    birthDate: "1994-05-10",
    heightCm: 165,
    weightKg: 74,
    goal: "LoseWeight",
    activity: "Light",
  },
  restrictions: ["Lactose"],
  mealsPerDay: 4,
  targets,
  planBlock: null,
};

export const portion = (foodCode: string, name: string, calories: number, patch: Partial<FoodPortion> = {}) => ({
  foodCode,
  name,
  group: "Meat" as const,
  measure: "piece",
  measureLabel: "piece",
  quantity: 1,
  amount: 100,
  unit: "Gram" as const,
  nutrition: { calories, macros },
  ...patch,
});

export const chicken = portion("grilled-chicken-breast", "Grilled chicken breast", 190);
export const rice = portion("white-rice", "White rice", 130, {
  group: "Grain",
  measure: "tablespoon",
  measureLabel: "tablespoons",
  quantity: 4,
});
export const pollock = portion("grilled-pollock", "Grilled pollock", 180, { group: "Seafood" });

export const plan: Plan = {
  id: "plan-1",
  targets,
  total: { calories: 1590, macros: { proteinG: 115, carbsG: 160, fatG: 52 } },
  meals: [
    {
      id: "lunch",
      name: "Lunch",
      time: "12:30:00",
      nutrition: { calories: 320, macros },
      items: [
        { id: "item-rice", portion: rice },
        { id: "item-chicken", portion: chicken },
      ],
    },
    { id: "dinner", name: "Dinner", time: "19:30:00", nutrition: { calories: 0, macros }, items: [] },
  ],
};

const item = (id: string, food: FoodPortion): DayItem => ({
  id,
  planned: food,
  portion: food,
  eaten: false,
  isInPlan: true,
});

const lunch: DayMeal = {
  id: "lunch",
  name: "Lunch",
  time: "12:30:00",
  status: "Pending",
  origin: "Plan",
  nutrition: { calories: 320, macros },
  eaten: { calories: 0, macros: { proteinG: 0, carbsG: 0, fatG: 0 } },
  items: [item("item-rice", rice), item("item-chicken", chicken)],
};

export const day: Day = {
  date: "2026-12-28",
  isToday: true,
  targets,
  total: { calories: 1590, macros },
  eaten: { calories: 0, macros: { proteinG: 0, carbsG: 0, fatG: 0 } },
  waterMl: 400,
  meals: [lunch, { ...lunch, id: "dinner", name: "Dinner", time: "19:30:00", items: [item("item-fish", pollock)] }],
};
