import { request } from "./client";
import type {
  ChatMessage,
  ChatSubject,
  Day,
  DaySummary,
  DraftItem,
  Food,
  MealStatus,
  Plan,
  Profile,
  ProfileRequest,
  SwapOption,
  SwapScope,
  User,
} from "./types";

export const api = {
  getUser: () => request<User>("GET", "users/me"),
  acceptConsent: (textVersion: string) => request<unknown>("POST", "users/me/consents", { textVersion }),
  deleteData: () => request<void>("DELETE", "users/me"),
  logOut: () => request<void>("POST", "auth/logout"),

  getProfile: () => request<Profile>("GET", "profiles/current"),
  previewProfile: (profile: ProfileRequest) => request<Profile>("POST", "profiles/preview", profile),
  saveProfile: (profile: ProfileRequest) => request<Profile>("POST", "profiles", profile),

  getFoods: () => request<Food[]>("GET", "foods"),

  generatePlan: () => request<Plan>("POST", "plans/proposal"),
  getProposal: () => request<Plan>("GET", "plans/proposal"),
  editProposalMeal: (mealId: string, name: string, time: string) =>
    request<Plan>("PUT", `plans/proposal/meals/${mealId}`, { name, time }),
  suggestProposalSwaps: (itemId: string) =>
    request<SwapOption[]>("POST", `plans/proposal/items/${itemId}/suggestions`),
  swapProposalItem: (itemId: string, replacement: DraftItem) =>
    request<Plan>("PUT", `plans/proposal/items/${itemId}`, replacement),
  confirmProposal: () => request<Plan>("POST", "plans/proposal/confirm"),

  getHistory: () => request<DaySummary[]>("GET", "days"),
  openDay: (date: string) => request<Day>("POST", `days/${date}/open`),
  editMeal: (date: string, mealId: string, name: string, time: string) =>
    request<Day>("PUT", `days/${date}/meals/${mealId}`, { name, time }),
  setMealStatus: (date: string, mealId: string, status: MealStatus) =>
    request<Day>("PUT", `days/${date}/meals/${mealId}/status`, { status }),
  addOffPlanMeal: (date: string, meal: { name: string; time: string; items: DraftItem[] }) =>
    request<Day>("POST", `days/${date}/meals`, meal),
  removeOffPlanMeal: (date: string, mealId: string) => request<Day>("DELETE", `days/${date}/meals/${mealId}`),
  changeItem: (date: string, itemId: string, change: { eaten: boolean; quantity: number }) =>
    request<Day>("PUT", `days/${date}/items/${itemId}`, change),
  suggestSwaps: (date: string, itemId: string) =>
    request<SwapOption[]>("POST", `days/${date}/items/${itemId}/suggestions`),
  swapItem: (date: string, itemId: string, replacement: DraftItem, scope: SwapScope) =>
    request<Day>("POST", `days/${date}/items/${itemId}/swap`, { replacement, scope }),
  addWater: (date: string, ml: number) => request<Day>("POST", `days/${date}/water`, { ml }),
  undoWater: (date: string) => request<Day>("DELETE", `days/${date}/water/last`),

  getMessages: () => request<ChatMessage[]>("GET", "chat/messages"),
  sendMessage: (text: string, subject: ChatSubject) =>
    request<ChatMessage[]>("POST", "chat/messages", { text, subject }),
};
