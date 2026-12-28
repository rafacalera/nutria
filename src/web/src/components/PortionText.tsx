import type { FoodPortion } from "../api/types";
import { formatAmount, formatQuantity } from "../lib/format";

export function PortionText({ portion }: { portion: FoodPortion }) {
  return (
    <span className="flex flex-wrap gap-x-2.5 text-sm text-muted">
      <span>{formatQuantity(portion)}</span>
      <span className="font-semibold text-eggplant">{formatAmount(portion)}</span>
      <span>{portion.nutrition.calories} kcal</span>
    </span>
  );
}
