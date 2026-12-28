import type { QueryClient } from "@tanstack/react-query";
import { Outlet, createRootRouteWithContext, createRoute, createRouter } from "@tanstack/react-router";
import type { ChatSubject } from "./api/types";
import { ChatPage } from "./pages/chat/ChatPage";
import { PastDayPage, TodayPage } from "./pages/day/DayPage";
import { HistoryPage } from "./pages/history/HistoryPage";
import { LoginPage } from "./pages/LoginPage";
import { ProfilePage } from "./pages/profile/ProfilePage";
import { ProposalPage } from "./pages/proposal/ProposalPage";

const root = createRootRouteWithContext<{ queryClient: QueryClient }>()({ component: Outlet });

const text = (value: unknown) => (typeof value === "string" ? value : undefined);

const routes = [
  createRoute({ getParentRoute: () => root, path: "/", component: TodayPage }),
  createRoute({ getParentRoute: () => root, path: "/day/$date", component: PastDayPage }),
  createRoute({ getParentRoute: () => root, path: "/history", component: HistoryPage }),
  createRoute({ getParentRoute: () => root, path: "/profile", component: ProfilePage }),
  createRoute({ getParentRoute: () => root, path: "/proposal", component: ProposalPage }),
  createRoute({
    getParentRoute: () => root,
    path: "/chat",
    component: ChatPage,
    validateSearch: (search): { about?: ChatSubject; draft?: string } => ({
      about: search.about === "Proposal" ? "Proposal" : undefined,
      draft: text(search.draft),
    }),
  }),
  createRoute({
    getParentRoute: () => root,
    path: "/login",
    component: LoginPage,
    validateSearch: (search): { error?: string } => ({ error: text(search.error) }),
  }),
] as const;

const routeTree = root.addChildren(routes);

export const createAppRouter = (queryClient: QueryClient) =>
  createRouter({ routeTree, context: { queryClient }, scrollRestoration: true });

declare module "@tanstack/react-router" {
  interface Register {
    router: ReturnType<typeof createAppRouter>;
  }
}
