import type { FoodPortion } from "../api/types";

const numbers = new Intl.NumberFormat("en-US", { maximumFractionDigits: 1 });
const longDate = new Intl.DateTimeFormat("en-US", { weekday: "long", month: "long", day: "numeric", timeZone: "UTC" });
const shortDate = new Intl.DateTimeFormat("en-US", { weekday: "short", month: "short", day: "numeric", timeZone: "UTC" });

export const formatNumber = (value: number) => numbers.format(value);
export const formatLiters = (ml: number) => `${numbers.format(ml / 1000)} L`;
export const formatDate = (isoDate: string) => longDate.format(new Date(isoDate));
export const formatShortDate = (isoDate: string) => shortDate.format(new Date(isoDate));

/** "12:30:00" from the API becomes "12:30". */
export const formatTime = (time: string) => time.slice(0, 5);

export const formatQuantity = (portion: FoodPortion) =>
  `${formatNumber(portion.quantity)} ${portion.measureLabel}`;

export const formatAmount = (portion: FoodPortion) =>
  `${formatNumber(portion.amount)} ${portion.unit === "Gram" ? "g" : "ml"}`;

export const formatDifference = (calories: number) =>
  calories === 0 ? "same calories" : `${calories > 0 ? "+" : "−"}${Math.abs(calories)} kcal in the day`;
