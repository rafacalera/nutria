import { describe, expect, it } from "vitest";
import type { DayMeal } from "../api/types";
import { pickColors } from "./foodColors";
import { formatDate, formatDifference, formatLiters } from "./format";
import { describeStatus, findCurrentMeal, findMealError } from "./meals";
import { plateBackground } from "./plate";

const meal = (id: string, status: DayMeal["status"], origin: DayMeal["origin"] = "Plan") =>
  ({ id, status, origin }) as DayMeal;

describe("format", () => {
  it("keeps the date of the API in any time zone", () => {
    expect(formatDate("2026-12-28")).toBe("Monday, December 28");
  });

  it("describes water and calorie differences", () => {
    expect(formatLiters(2590)).toBe("2.6 L");
    expect([0, 12, -30].map(formatDifference)).toEqual([
      "same calories",
      "+12 kcal in the day",
      "−30 kcal in the day",
    ]);
  });
});

describe("plate", () => {
  it("sizes each slice by its calories", () => {
    const background = plateBackground([
      { color: "red", calories: 300 },
      { color: "blue", calories: 100 },
    ]);

    expect(background).toContain("red 2.0deg 268.0deg");
    expect(background).toContain("blue 272.0deg 358.0deg");
  });

  it("handles a single item and a meal without calories", () => {
    expect(plateBackground([{ color: "red", calories: 10 }])).toBe("red");
    expect(plateBackground([{ color: "red", calories: 0 }])).toBe("var(--color-dish)");
  });
});

describe("food colors", () => {
  it("never repeats a color inside a meal", () => {
    const vegetables = Array.from({ length: 8 }, (_, index) => ({
      foodCode: `vegetable-${index}`,
      group: "Vegetable" as const,
    }));

    expect(new Set(pickColors(vegetables)).size).toBe(8);
  });
});

describe("meals", () => {
  it("points to the first pending meal", () => {
    const meals = [meal("a", "Done"), meal("b", "Pending"), meal("c", "Pending")];
    const current = findCurrentMeal(meals);

    expect(current?.id).toBe("b");
    expect(meals.map((item) => describeStatus(item, current))).toEqual(["Done", "Up next", "Later"]);
  });

  it("falls back to the last meal when the day is over", () => {
    expect(findCurrentMeal([meal("a", "Done"), meal("b", "Skipped")])?.id).toBe("b");
  });

  it.each([
    [" ", "12:00", "Give the meal a name."],
    ["Lunch", "24:00", "Use a time between 00:00 and 23:59."],
    ["Lunch", "19:30", "Dinner is already at this time."],
    ["Lunch", "13:00", null],
  ])("checks the meal %j at %s", (name, time, expected) => {
    expect(findMealError(name, time, [{ name: "Dinner", time: "19:30:00" }])).toBe(expected);
  });
});
