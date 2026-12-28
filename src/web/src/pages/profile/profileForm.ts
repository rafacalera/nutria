import type { ActivityLevel, Goal, PlanBlock, Profile, ProfileRequest, Restriction, Sex } from "../../api/types";

export interface ProfileForm {
  goal: Goal;
  sex: Sex | null;
  birthDate: string;
  heightCm: string;
  weightKg: string;
  activity: ActivityLevel;
  mealsPerDay: number;
  restrictions: Restriction[];
}

export const emptyForm: ProfileForm = {
  goal: "LoseWeight",
  sex: null,
  birthDate: "",
  heightCm: "",
  weightKg: "",
  activity: "Light",
  mealsPerDay: 4,
  restrictions: [],
};

export const goals: { value: Goal; label: string }[] = [
  { value: "LoseWeight", label: "Lose weight" },
  { value: "MaintainWeight", label: "Maintain weight" },
  { value: "GainMuscle", label: "Gain muscle" },
  { value: "EatBetter", label: "Eat better" },
];

export const sexes: { value: Sex; label: string }[] = [
  { value: "Female", label: "Female" },
  { value: "Male", label: "Male" },
];

export const activities: { value: ActivityLevel; label: string }[] = [
  { value: "Sedentary", label: "Almost no exercise" },
  { value: "Light", label: "Light, 1 to 3 times a week" },
  { value: "Moderate", label: "Moderate, 3 to 5 times a week" },
  { value: "Intense", label: "Intense, 6 or 7 times a week" },
];

export const restrictions: { value: Restriction; label: string }[] = [
  { value: "Lactose", label: "Lactose" },
  { value: "Gluten", label: "Gluten" },
  { value: "Peanuts", label: "Peanuts" },
  { value: "Seafood", label: "Seafood" },
  { value: "Meat", label: "Meat" },
  { value: "Eggs", label: "Eggs" },
];

export const blockReasons: Record<PlanBlock, string> = {
  Underage: "Plans are only for people aged 18 or over.",
  UnderweightLosingWeight:
    "Your weight is already low for your height, so we do not create a plan to lose weight. Talk to a nutritionist or doctor.",
  MissingConsent: "Accept the use of your health data to continue.",
};

export const toForm = (profile: Profile): ProfileForm => ({
  ...profile.body,
  heightCm: String(profile.body.heightCm),
  weightKg: String(profile.body.weightKg),
  mealsPerDay: profile.mealsPerDay,
  restrictions: profile.restrictions,
});

const toNumber = (text: string) => Number(text.trim().replace(",", "."));

/** Returns null while a field is missing or is not a number. The API checks the accepted ranges. */
export function toRequest(form: ProfileForm): ProfileRequest | null {
  const heightCm = toNumber(form.heightCm);
  const weightKg = toNumber(form.weightKg);
  if (!form.sex || !/^\d{4}-\d{2}-\d{2}$/.test(form.birthDate) || !(heightCm > 0) || !(weightKg > 0)) return null;

  return {
    body: { sex: form.sex, birthDate: form.birthDate, heightCm, weightKg, goal: form.goal, activity: form.activity },
    restrictions: form.restrictions,
    mealsPerDay: form.mealsPerDay,
  };
}

export const isSameProfile = (saved: Profile | undefined, request: ProfileRequest) =>
  saved !== undefined && JSON.stringify(toRequest(toForm(saved))) === JSON.stringify(request);
