import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { expect, it } from "vitest";
import { openApp, problem } from "../../test/fakeApi";
import { day, plan, pollock } from "../../test/fixtures";

const option = { portion: pollock, caloriesDifference: -10 };

it("swaps an item for a suggestion of the AI", async () => {
  const [lunch, dinner] = plan.meals;
  const swapped = {
    ...plan,
    meals: [{ ...lunch, items: [lunch!.items[0], { id: "item-chicken", portion: pollock }] }, dinner],
  };
  const app = openApp("/proposal", {
    "GET plans/proposal": plan,
    "POST plans/proposal/items/item-chicken/suggestions": [option],
    "PUT plans/proposal/items/item-chicken": swapped,
  });

  await userEvent.click(await screen.findByRole("button", { name: "Swap Grilled chicken breast" }));
  await userEvent.click(await screen.findByRole("button", { name: /Grilled pollock.*−10 kcal/ }));

  await screen.findByRole("button", { name: "Swap Grilled pollock" });
  expect(screen.queryByText("AI suggestions in place of Grilled pollock")).toBeNull();
  expect(app.bodyOf("PUT plans/proposal/items/item-chicken")).toMatchObject({
    foodCode: "grilled-pollock",
    measure: "piece",
    quantity: 1,
  });
});

it("refuses a repeated time and saves a valid one", async () => {
  const app = openApp("/proposal", {
    "GET plans/proposal": plan,
    "PUT plans/proposal/meals/lunch": plan,
  });

  await userEvent.click(await screen.findByRole("button", { name: "Edit name and time of Lunch" }));
  await userEvent.clear(screen.getByLabelText("Time"));
  await userEvent.type(screen.getByLabelText("Time"), "19:30");
  await userEvent.click(screen.getByRole("button", { name: "Save" }));
  expect(screen.getByRole("alert").textContent).toBe("Dinner is already at this time.");

  await userEvent.clear(screen.getByLabelText("Time"));
  await userEvent.type(screen.getByLabelText("Time"), "13:00");
  await userEvent.click(screen.getByRole("button", { name: "Save" }));

  await screen.findByRole("button", { name: "Edit name and time of Lunch" });
  expect(app.bodyOf("PUT plans/proposal/meals/lunch")).toEqual({ name: "Lunch", time: "13:00:00" });
});

it("confirms the plan and opens today", async () => {
  let isWaiting = true;
  openApp("/proposal", {
    "GET plans/proposal": () => (isWaiting ? plan : problem(404, "No proposal.")),
    "POST plans/proposal/confirm": () => {
      isWaiting = false;
      return plan;
    },
    "POST days/today/open": day,
    "GET chat/messages": [],
  });

  await userEvent.click(await screen.findByRole("button", { name: "Use this plan" }));

  await screen.findByRole("heading", { name: "Monday, December 28" });
  await waitFor(() => expect(screen.queryByRole("link", { name: "Review your new plan" })).toBeNull());
});

it("sends the user to the profile when there is no proposal", async () => {
  openApp("/proposal", { "GET plans/proposal": problem(404, "No proposal.") });

  await screen.findByRole("heading", { name: "Your profile" });
});
