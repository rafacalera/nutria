import type { FoodPortion } from "../api/types";
import { pickColors } from "../lib/foodColors";
import { plateBackground } from "../lib/plate";

export function Plate({ portions, className = "" }: { portions: FoodPortion[]; className?: string }) {
  const colors = pickColors(portions);
  const slices = portions.map((portion, index) => ({ color: colors[index]!, calories: portion.nutrition.calories }));

  return (
    <span
      aria-hidden="true"
      className={`block aspect-square rounded-full border-white ${className}`}
      style={{ background: plateBackground(slices), backgroundClip: "padding-box" }}
    />
  );
}
