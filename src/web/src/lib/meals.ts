import type { DayMeal } from "../api/types";

export const findCurrentMeal = (meals: DayMeal[]) =>
  meals.find((meal) => meal.status === "Pending") ?? meals.at(-1);

export function describeStatus(meal: DayMeal, current: DayMeal | undefined): string {
  if (meal.origin === "OffPlan") return "Off-plan";
  if (meal.status === "Pending") return meal.id === current?.id ? "Up next" : "Later";

  return meal.status;
}

export function findMealError(name: string, time: string, otherMeals: { name: string; time: string }[]): string | null {
  if (!name.trim()) return "Give the meal a name.";
  if (!/^([01]\d|2[0-3]):[0-5]\d$/.test(time)) return "Use a time between 00:00 and 23:59.";
  const clash = otherMeals.find((meal) => meal.time.startsWith(time));

  return clash ? `${clash.name} is already at this time.` : null;
}
