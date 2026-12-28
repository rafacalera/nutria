import { queryOptions, useIsMutating, useMutation, useQueryClient } from "@tanstack/react-query";
import { hasStatus } from "./client";
import { api } from "./endpoints";
import type { Day, Plan } from "./types";

export const TODAY = "today";

export const userQuery = queryOptions({ queryKey: ["user"], queryFn: api.getUser });
export const profileQuery = queryOptions({ queryKey: ["profile"], queryFn: api.getProfile });
export const foodsQuery = queryOptions({ queryKey: ["foods"], queryFn: api.getFoods, staleTime: Infinity });
export const proposalQuery = queryOptions({ queryKey: ["proposal"], queryFn: api.getProposal });
export const historyQuery = queryOptions({ queryKey: ["history"], queryFn: api.getHistory });
export const messagesQuery = queryOptions({ queryKey: ["messages"], queryFn: api.getMessages });
export const dayQuery = (date: string) =>
  queryOptions({ queryKey: ["day", date], queryFn: () => api.openDay(date) });

const dayChangeKey = ["day-change"];

/** The shared scope runs changes one after the other, so quick taps never compete for the same document. */
export function useDayChange<T>(key: string, change: (value: T) => Promise<Day>) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationKey: dayChangeKey,
    mutationFn: change,
    scope: { id: "day" },
    onSuccess: (day) => {
      queryClient.setQueryData(dayQuery(key).queryKey, day);
      void queryClient.invalidateQueries({ queryKey: historyQuery.queryKey });
    },
    onError: (error) => {
      if (hasStatus(error, 409)) void queryClient.invalidateQueries({ queryKey: dayQuery(key).queryKey });
    },
  });
}

/** A change to an item sends its whole state, so it must wait for the pending ones or it would undo them. */
export const useIsDayChanging = () => useIsMutating({ mutationKey: dayChangeKey }) > 0;

export function useProposalChange<T>(change: (value: T) => Promise<Plan>) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: change,
    scope: { id: "proposal" },
    onSuccess: (plan) => queryClient.setQueryData(proposalQuery.queryKey, plan),
    onError: (error) => {
      if (hasStatus(error, 409)) void queryClient.invalidateQueries({ queryKey: proposalQuery.queryKey });
    },
  });
}
