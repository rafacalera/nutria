import { MutationCache, QueryCache, QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { RouterProvider } from "@tanstack/react-router";
import { ApiError, hasStatus } from "./api/client";
import { createAppRouter } from "./router";

const MAXIMUM_RETRIES = 2;

export function createApp() {
  const goToLogin = (error: Error) => {
    if (hasStatus(error, 401)) void router.navigate({ to: "/login" });
  };
  const queryClient = new QueryClient({
    queryCache: new QueryCache({ onError: goToLogin }),
    mutationCache: new MutationCache({ onError: goToLogin }),
    defaultOptions: {
      queries: {
        retry: (failures, error) =>
          failures < MAXIMUM_RETRIES && error instanceof ApiError && (error.status === 0 || error.status >= 500),
      },
    },
  });
  const router = createAppRouter(queryClient);

  return (
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  );
}
