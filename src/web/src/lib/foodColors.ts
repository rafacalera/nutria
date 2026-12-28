import type { FoodGroup, FoodPortion } from "../api/types";

const shades: Record<FoodGroup, string[]> = {
  Grain: ["#E6DCEB", "#B9722F", "#F2D25C", "#A97B4F"],
  Vegetable: ["#3F7D3A", "#8FB55A", "#D9573F", "#CFE3A1", "#24572C"],
  Fruit: ["#E8743B", "#F2CF3A", "#B8323A", "#6B2C63"],
  Fat: ["#C9B037", "#EFE3B8", "#8C7A1F"],
  Seafood: ["#F2B8A0", "#E08A6D"],
  Meat: ["#D98F4E", "#8A2E2E", "#C26A4A"],
  Dairy: ["#D3DDF0", "#A9BCE0"],
  Drink: ["#E3D3BC", "#8B5E3C"],
  Egg: ["#FFC02E", "#E0A11B"],
  Sweet: ["#7B4A2B", "#C98B3C"],
  Legume: ["#7A3B2E", "#8C6A2F", "#4A2A35"],
  Nut: ["#A98352", "#6E5130"],
};

const signature: Record<string, string> = {
  "carioca-beans": "#7A3B2E",
  "black-beans": "#4A2A35",
  "sweet-potato": "#A0487E",
  carrot: "#EF8A32",
  tomato: "#D9573F",
  "whole-wheat-bread": "#B9722F",
  "white-rice": "#E6DCEB",
  "brown-rice": "#A97B4F",
};

/** Gives each item of a meal its own color, so the plate and the list can be matched. */
export function pickColors(portions: Pick<FoodPortion, "foodCode" | "group">[]): string[] {
  const used = new Set<string>();

  return portions.map(({ foodCode, group }) => {
    const candidates = [signature[foodCode], ...shades[group], ...Object.values(shades).flat()];
    const color = candidates.find((candidate) => candidate && !used.has(candidate)) ?? shades[group][0]!;
    used.add(color);

    return color;
  });
}
