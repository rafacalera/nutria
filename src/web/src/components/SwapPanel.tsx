import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { useState } from "react";
import type { ChatSubject, FoodPortion, SwapOption, SwapScope } from "../api/types";
import { pickColors } from "../lib/foodColors";
import { formatDifference } from "../lib/format";
import { Button } from "./Button";
import { Choice } from "./Choice";
import { ErrorMessage } from "./ErrorMessage";
import { PortionText } from "./PortionText";

interface Props {
  itemId: string;
  portion: FoodPortion;
  subject: ChatSubject;
  canChangePlan?: boolean;
  isSaving: boolean;
  error: Error | null;
  loadOptions: () => Promise<SwapOption[]>;
  onChoose: (option: SwapOption, scope: SwapScope) => void;
}

const scopes: { value: SwapScope; label: string }[] = [
  { value: "Day", label: "Only today" },
  { value: "Plan", label: "In the whole plan" },
];

export function SwapPanel(props: Props) {
  const { itemId, portion, subject, canChangePlan = false, isSaving, error, loadOptions, onChoose } = props;
  const [scope, setScope] = useState<SwapScope>("Day");
  const suggestions = useQuery({
    queryKey: ["suggestions", itemId, portion.foodCode, portion.quantity],
    queryFn: loadOptions,
    staleTime: Infinity,
    refetchOnWindowFocus: false,
    retry: false,
  });

  return (
    <div className="my-3 flex flex-col gap-3 rounded-2xl bg-panel p-4">
      <p className="font-bold">AI suggestions in place of {portion.name}</p>
      {canChangePlan && (
        <Choice label="Where to swap" options={scopes} isSelected={(value) => value === scope} onSelect={setScope} />
      )}
      {suggestions.isFetching && (
        <p role="status" className="text-muted">
          Looking for good swaps…
        </p>
      )}
      {suggestions.isError && !suggestions.isFetching && (
        <div className="flex flex-col items-start gap-2">
          <ErrorMessage error={suggestions.error} />
          <Button variant="accent" onClick={() => void suggestions.refetch()}>
            Try again
          </Button>
        </div>
      )}
      <div className="grid gap-2 sm:grid-cols-3">
        {suggestions.data?.map((option) => (
          <button
            key={option.portion.foodCode}
            type="button"
            disabled={isSaving}
            onClick={() => onChoose(option, scope)}
            className="flex min-h-20 flex-col gap-0.5 rounded-xl bg-white px-3.5 py-3 text-left disabled:opacity-50"
          >
            <span className="flex items-center gap-2 font-semibold">
              <span
                aria-hidden="true"
                className="size-3 shrink-0 rounded-full"
                style={{ background: pickColors([option.portion])[0] }}
              />
              {option.portion.name}
            </span>
            <PortionText portion={option.portion} />
            <span className="text-[13px] text-muted">{formatDifference(option.caloriesDifference)}</span>
          </button>
        ))}
      </div>
      <ErrorMessage error={error} />
      <Link
        to="/chat"
        search={{ about: subject, draft: `Suggest another option for ${portion.name}` }}
        className="flex min-h-11 items-center self-start font-semibold text-beet underline"
      >
        Ask for another option in chat
      </Link>
    </div>
  );
}
