import { screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { expect, it } from "vitest";
import type { Day, DayMeal } from "../../api/types";
import { openApp, problem } from "../../test/fakeApi";
import { day, plan, pollock } from "../../test/fixtures";

const [lunch, dinner] = day.meals as [DayMeal, DayMeal];
const withLunch = (patch: Partial<DayMeal>): Day => ({ ...day, meals: [{ ...lunch, ...patch }, dinner] });
const base = { "POST days/today/open": day, "GET chat/messages": [] };

it("marks a meal as eaten and undoes it", async () => {
  const sent: string[] = [];
  openApp("/", {
    ...base,
    "PUT days/2026-12-28/meals/lunch/status": ({ status }: { status: DayMeal["status"] }) => {
      sent.push(status);
      return withLunch({ status });
    },
  });

  await userEvent.click(await screen.findByRole("button", { name: "I ate it" }));
  await screen.findByRole("heading", { name: "Dinner, 19:30" });
  await userEvent.click(screen.getByRole("button", { name: /12:30Lunch/ }));
  await userEvent.click(screen.getByRole("button", { name: "Eaten ✓" }));

  await screen.findByRole("button", { name: "I ate it" });
  expect(sent).toEqual(["Done", "Pending"]);
});

it("swaps an item in the whole plan", async () => {
  const app = openApp("/", {
    ...base,
    "POST days/2026-12-28/items/item-chicken/suggestions": [{ portion: pollock, caloriesDifference: 0 }],
    "POST days/2026-12-28/items/item-chicken/swap": day,
  });

  await userEvent.click(await screen.findByRole("button", { name: "Swap Grilled chicken breast" }));
  await userEvent.click(screen.getByRole("button", { name: "In the whole plan" }));
  await userEvent.click(await screen.findByRole("button", { name: /Grilled pollock.*same calories/ }));

  await screen.findByText("Grilled pollock is in your plan from today on.");
  expect(app.bodyOf("POST days/2026-12-28/items/item-chicken/swap")).toMatchObject({
    replacement: { foodCode: "grilled-pollock", measure: "piece", quantity: 1 },
    scope: "Plan",
  });
});

it("runs quick taps on water one after the other", async () => {
  let running = 0;
  let mostAtOnce = 0;
  let waterMl = day.waterMl;
  openApp("/", {
    ...base,
    "POST days/2026-12-28/water": async ({ ml }: { ml: number }) => {
      mostAtOnce = Math.max(mostAtOnce, ++running);
      await Promise.resolve();
      running--;
      waterMl += ml;
      return { ...day, waterMl };
    },
  });

  const drink = await screen.findByRole("button", { name: "Drank a glass, 200 ml" });
  await userEvent.tripleClick(drink);

  await screen.findByText("1 L of at least 2.6 L");
  expect(mostAtOnce).toBe(1);
});

it("logs an off-plan meal with foods from the list", async () => {
  const banana = {
    code: "cavendish-banana",
    name: "Cavendish banana",
    group: "Fruit",
    unit: "Gram",
    per100: { calories: 92, proteinG: 1.4, carbsG: 23.8, fatG: 0.1 },
    measures: [{ name: "unit", plural: "units", amount: 80 }],
  };
  const app = openApp("/", { ...base, "GET foods": [banana], "POST days/2026-12-28/meals": day });

  await userEvent.click(await screen.findByRole("button", { name: "Log an off-plan meal" }));
  const form = within(screen.getByRole("form", { name: "Off-plan meal" }));
  await userEvent.click(form.getByRole("button", { name: "Save meal" }));
  expect(form.getByRole("alert").textContent).toBe("Add at least one food.");

  await userEvent.clear(form.getByLabelText("Time"));
  await userEvent.type(form.getByLabelText("Time"), "21:15");
  await userEvent.type(form.getByLabelText("Add a food"), "BANANA");
  await userEvent.click(await form.findByRole("button", { name: "Cavendish banana" }));
  await userEvent.clear(form.getByLabelText("Amount"));
  await userEvent.type(form.getByLabelText("Amount"), "2");
  expect(form.getByText("147 kcal")).toBeTruthy();
  await userEvent.click(form.getByRole("button", { name: "Save meal" }));

  await screen.findByRole("button", { name: "Log an off-plan meal" });
  expect(app.bodyOf("POST days/2026-12-28/meals")).toEqual({
    name: "Snack",
    time: "21:15:00",
    items: [{ foodCode: "cavendish-banana", measure: "unit", quantity: 2 }],
  });
});

it("shows what was planned after the amount changes", async () => {
  const [rice, chicken] = lunch.items;
  const app = openApp("/", {
    ...base,
    "PUT days/2026-12-28/items/item-rice": withLunch({
      items: [{ ...rice!, portion: { ...rice!.portion, quantity: 4.5 } }, chicken!],
    }),
  });

  await userEvent.click(await screen.findByRole("button", { name: /Change the amount of White rice/ }));
  await userEvent.click(screen.getByRole("button", { name: "More White rice" }));

  await screen.findByText("Planned: White rice, 4 tablespoons, 130 kcal");
  expect(app.bodyOf("PUT days/2026-12-28/items/item-rice")).toEqual({ eaten: false, quantity: 4.5 });
});

it("reloads the day when it changed somewhere else", async () => {
  let opened = 0;
  openApp("/", {
    ...base,
    "POST days/today/open": () => (++opened === 1 ? day : { ...day, waterMl: 1000 }),
    "POST days/2026-12-28/water": () => problem(409, "The day changed. Try again."),
  });

  await userEvent.click(await screen.findByRole("button", { name: "Drank a glass, 200 ml" }));

  await screen.findByText("1 L of at least 2.6 L");
  expect(screen.getByRole("alert").textContent).toBe("The day changed. Try again.");
});

it("sends a user who is not logged in to the login", async () => {
  openApp("/", { "POST days/today/open": problem(401, "Log in first.") });

  expect((await screen.findByRole("link", { name: "Continue with Google" })).getAttribute("href")).toBe(
    "/api/auth/login",
  );
});

it("opens a past day from the history", async () => {
  openApp("/history", {
    "GET days": [
      {
        date: "2026-12-27",
        targetCalories: 1600,
        targetMacros: day.targets.macros,
        eaten: { calories: 1480, macros: { proteinG: 100, carbsG: 150, fatG: 50 } },
        waterMl: 2000,
        targetWaterMl: 2590,
      },
    ],
    "POST days/2026-12-27/open": { ...day, date: "2026-12-27", isToday: false },
  });

  expect(await screen.findByText("1,480 kcal")).toBeTruthy();
  await userEvent.click(screen.getByRole("link", { name: "Sun, Dec 27" }));

  await screen.findByRole("heading", { name: "Sunday, December 27" });
  expect(screen.queryByRole("button", { name: "Edit name and time of Lunch" })).toBeNull();
});

it("does not lose a new amount when the item is marked right after", async () => {
  const change = Promise.withResolvers<Day>();
  const [rice, chicken] = lunch.items;
  const app = openApp("/", { ...base, "PUT days/2026-12-28/items/item-rice": () => change.promise });

  await userEvent.click(await screen.findByRole("button", { name: /Change the amount of White rice/ }));
  await userEvent.click(screen.getByRole("button", { name: "More White rice" }));
  await userEvent.click(screen.getByRole("checkbox", { name: "I ate White rice" }));
  change.resolve(withLunch({ items: [{ ...rice!, portion: { ...rice!.portion, quantity: 4.5 } }, chicken!] }));
  await screen.findByText(/^Planned: White rice/);
  await userEvent.click(screen.getByRole("checkbox", { name: "I ate White rice" }));

  const sent = app.calls.filter((call) => call.route.startsWith("PUT")).map((call) => call.body);
  expect(sent).toEqual([
    { eaten: false, quantity: 4.5 },
    { eaten: true, quantity: 4.5 },
  ]);
});

it("shows the page of today when today is opened from the history", async () => {
  const app = openApp("/day/2026-12-28", { ...base, "POST days/2026-12-28/open": day });

  await screen.findByRole("button", { name: "I ate it" });

  expect(window.location.pathname).toBe("/");
  expect(app.calls.some((call) => call.route === "POST days/today/open")).toBe(true);
});

it("does not mark an item while its swap is being saved", async () => {
  const swap = Promise.withResolvers<Day>();
  const app = openApp("/", {
    ...base,
    "POST days/2026-12-28/items/item-rice/suggestions": [{ portion: pollock, caloriesDifference: 0 }],
    "POST days/2026-12-28/items/item-rice/swap": () => swap.promise,
  });

  await userEvent.click(await screen.findByRole("button", { name: "Swap White rice" }));
  await userEvent.click(await screen.findByRole("button", { name: /Grilled pollock.*same calories/ }));
  await userEvent.click(screen.getByRole("checkbox", { name: "I ate White rice" }));
  swap.resolve(day);
  await screen.findByText("Grilled pollock is in for this day only.");

  expect(app.calls.filter((call) => call.route.startsWith("PUT"))).toEqual([]);
});

it("links to a proposal that is waiting for review", async () => {
  openApp("/", { ...base, "GET plans/proposal": plan });

  await userEvent.click(await screen.findByRole("link", { name: "Review your new plan" }));

  await screen.findByRole("heading", { name: "Your plan is ready to review" });
});
