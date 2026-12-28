import { useQuery } from "@tanstack/react-query";
import { api } from "../../api/endpoints";
import { TODAY, dayQuery, proposalQuery, useDayChange, useProposalChange } from "../../api/queries";
import type { SuggestedSwap, SwapScope } from "../../api/types";
import { Button } from "../../components/Button";
import { ErrorMessage } from "../../components/ErrorMessage";
import { PortionText } from "../../components/PortionText";
import { formatDifference } from "../../lib/format";

export function SuggestedSwapActions({ swap }: { swap: SuggestedSwap }) {
  return swap.subject === "Day" ? <DaySwap swap={swap} /> : <ProposalSwap swap={swap} />;
}

function DaySwap({ swap }: { swap: SuggestedSwap }) {
  const day = useQuery({ ...dayQuery(TODAY), enabled: false }).data;
  const item = day?.date === swap.date ? day?.meals.flatMap((meal) => meal.items).find(({ id }) => id === swap.itemId) : undefined;
  const change = useDayChange(TODAY, (scope: SwapScope) => api.swapItem(swap.date!, swap.itemId, swap.replacement, scope));

  return (
    <Suggestion swap={swap} currentCode={item?.portion.foodCode} error={change.error}>
      <Button variant="accent" disabled={change.isPending} onClick={() => change.mutate("Day")}>
        Only today
      </Button>
      {item?.isInPlan && (
        <Button variant="accent" disabled={change.isPending} onClick={() => change.mutate("Plan")}>
          In the whole plan
        </Button>
      )}
    </Suggestion>
  );
}

function ProposalSwap({ swap }: { swap: SuggestedSwap }) {
  const proposal = useQuery(proposalQuery).data;
  const item = proposal?.meals.flatMap((meal) => meal.items).find(({ id }) => id === swap.itemId);
  const change = useProposalChange(() => api.swapProposalItem(swap.itemId, swap.replacement));

  return (
    <Suggestion swap={swap} currentCode={item?.portion.foodCode} error={change.error}>
      <Button variant="accent" disabled={change.isPending} onClick={() => change.mutate(undefined)}>
        Swap in the plan
      </Button>
    </Suggestion>
  );
}

function Suggestion(props: {
  swap: SuggestedSwap;
  currentCode: string | undefined;
  error: Error | null;
  children: React.ReactNode;
}) {
  const { swap, currentCode, error, children } = props;

  return (
    <div className="flex flex-col gap-2 rounded-xl border-2 border-line bg-white p-3">
      <p className="font-semibold">
        {swap.replacement.name} in place of {swap.original.name}
      </p>
      <PortionText portion={swap.replacement} />
      <p className="text-[13px] text-muted">{formatDifference(swap.caloriesDifference)}</p>
      {currentCode === swap.original.foodCode && <div className="flex flex-wrap gap-2">{children}</div>}
      {currentCode === swap.replacement.foodCode && <p className="font-semibold text-leaf">Swap done.</p>}
      <ErrorMessage error={error} />
    </div>
  );
}
