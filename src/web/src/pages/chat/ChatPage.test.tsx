import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { expect, it } from "vitest";
import type { ChatMessage, Day } from "../../api/types";
import { openApp, problem } from "../../test/fakeApi";
import { chicken, day, plan, pollock } from "../../test/fixtures";

const suggestedSwap = {
  subject: "Day" as const,
  date: day.date,
  itemId: "item-chicken",
  original: chicken,
  replacement: pollock,
  caloriesDifference: -10,
};

const answerWith = (swap: ChatMessage["suggestedSwap"]) => ({ text }: { text: string }) => [
  { id: "1", author: "User", text, suggestedSwap: null },
  { id: "2", author: "Assistant", text: "Try fish.", suggestedSwap: swap },
];

it("accepts a swap suggested in the chat", async () => {
  const [lunch, dinner] = day.meals;
  const swapped = {
    ...day,
    meals: [
      { ...lunch, items: lunch!.items.map((item) => (item.id === "item-chicken" ? { ...item, portion: pollock } : item)) },
      dinner,
    ],
  } as Day;
  const app = openApp("/chat", {
    "POST days/today/open": day,
    "GET chat/messages": [],
    "POST chat/messages": answerWith(suggestedSwap),
    "POST days/2026-12-28/items/item-chicken/swap": swapped,
  });

  await userEvent.type(await screen.findByLabelText("Your question"), "No chicken at home{Enter}");
  await userEvent.click(await screen.findByRole("button", { name: "Only today" }));

  await screen.findByText("Swap done.");
  expect(screen.queryByRole("button", { name: "Only today" })).toBeNull();
  expect(app.bodyOf("POST chat/messages")).toEqual({ text: "No chicken at home", subject: "Day" });
  expect(app.bodyOf("POST days/2026-12-28/items/item-chicken/swap")).toMatchObject({ scope: "Day" });
});

it("talks about the proposal without opening the day", async () => {
  const app = openApp("/chat?about=Proposal&draft=Suggest%20another%20option", {
    "GET plans/proposal": plan,
    "GET chat/messages": [],
    "POST chat/messages": answerWith({ ...suggestedSwap, subject: "Proposal", date: null }),
  });

  expect((await screen.findByLabelText<HTMLInputElement>("Your question")).value).toBe("Suggest another option");
  await userEvent.click(screen.getByRole("button", { name: "Send" }));

  await screen.findByRole("button", { name: "Swap in the plan" });
  expect(app.bodyOf("POST chat/messages")).toMatchObject({ subject: "Proposal" });
  expect(app.calls.some((call) => call.route.startsWith("POST days"))).toBe(false);
});

it("gives the question back when the answer fails", async () => {
  openApp("/chat", {
    "POST days/today/open": day,
    "GET chat/messages": [],
    "POST chat/messages": () => problem(503, "The AI service is not available."),
  });

  await userEvent.type(await screen.findByLabelText("Your question"), "Why this water?{Enter}");

  expect((await screen.findByRole("alert")).textContent).toBe("The AI service is not available.");
  expect(screen.getByLabelText<HTMLInputElement>("Your question").value).toBe("Why this water?");
});
