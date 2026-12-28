import { act, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { expect, it } from "vitest";
import { openApp, problem } from "../../test/fakeApi";
import { plan, profile, user } from "../../test/fixtures";

const generateButton = () => screen.findByRole<HTMLButtonElement>("button", { name: "Generate my plan" });

it("saves the profile after consent and opens the proposal", async () => {
  const generation = Promise.withResolvers<typeof plan>();
  const slowReload = new Promise(() => {});
  let reads = 0;
  const app = openApp("/profile", {
    "GET users/me": { ...user, hasConsent: false },
    "GET profiles/current": () => (++reads === 1 ? problem(404, "No profile yet.") : slowReload),
    "POST profiles/preview": profile,
    "POST users/me/consents": {},
    "POST profiles": profile,
    "POST plans/proposal": () => generation.promise,
    "GET plans/proposal": plan,
  });

  await userEvent.click(await screen.findByRole("button", { name: "Female" }));
  await userEvent.type(screen.getByLabelText("Birth date"), "1994-05-10");
  await userEvent.type(screen.getByLabelText("Height, cm"), "165");
  await userEvent.type(screen.getByLabelText("Weight, kg"), "74,5");
  await userEvent.click(screen.getByRole("button", { name: "Lactose" }));
  expect((await generateButton()).disabled).toBe(true);
  expect(app.calls.some((call) => call.route === "POST profiles/preview")).toBe(false);

  await userEvent.click(screen.getByRole("checkbox"));
  await screen.findByText(/1,600 kcal/);
  await userEvent.click(await generateButton());
  await waitFor(() => expect(app.calls.some((call) => call.route === "POST plans/proposal")).toBe(true));
  await act(() => new Promise((flushed) => setTimeout(flushed)));
  expect(screen.getByRole("heading", { name: "Building your plan" })).toBeTruthy();
  generation.resolve(plan);

  await screen.findByRole("heading", { name: "Your plan is ready to review" });
  expect(app.bodyOf("POST users/me/consents")).toEqual({ textVersion: "2026-12-v1" });
  expect(app.bodyOf("POST profiles")).toEqual({
    body: {
      sex: "Female",
      birthDate: "1994-05-10",
      heightCm: 165,
      weightKg: 74.5,
      goal: "LoseWeight",
      activity: "Light",
    },
    restrictions: ["Lactose"],
    mealsPerDay: 4,
  });
});

it("does not generate a plan for a blocked profile", async () => {
  openApp("/profile", {
    "GET users/me": user,
    "GET profiles/current": profile,
    "POST profiles/preview": { ...profile, planBlock: "Underage" },
  });

  await screen.findByText("Plans are only for people aged 18 or over.");

  expect((await generateButton()).disabled).toBe(true);
});

it("keeps the form and offers a retry when the generation fails", async () => {
  const app = openApp("/profile", {
    "GET users/me": user,
    "GET profiles/current": profile,
    "POST profiles/preview": profile,
    "POST plans/proposal": () => problem(503, "The AI could not build a plan. Try again."),
  });

  const button = await generateButton();
  await waitFor(() => expect(button.disabled).toBe(false));
  await userEvent.click(button);

  expect((await screen.findByRole("alert")).textContent).toBe("The AI could not build a plan. Try again.");
  expect(screen.getByRole("button", { name: "Try again" })).toBeTruthy();
  expect(screen.getByLabelText<HTMLInputElement>("Weight, kg").value).toBe("74");
  expect(app.calls.some((call) => call.route === "POST profiles")).toBe(false);
});

it("deletes the data only after a confirmation", async () => {
  const app = openApp("/profile", {
    "GET users/me": user,
    "GET profiles/current": profile,
    "POST profiles/preview": profile,
    "DELETE users/me": () => problem(503, "Try again later."),
  });

  await userEvent.click(await screen.findByRole("button", { name: "Delete all my data" }));
  expect(app.calls.some((call) => call.route === "DELETE users/me")).toBe(false);
  await userEvent.click(screen.getByRole("button", { name: "Delete for good" }));

  expect((await screen.findByRole("alert")).textContent).toBe("Try again later.");
  expect(app.calls.some((call) => call.route === "DELETE users/me")).toBe(true);
});
