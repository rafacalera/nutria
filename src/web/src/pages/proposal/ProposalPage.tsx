import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link, Navigate, useNavigate } from "@tanstack/react-router";
import { useState } from "react";
import { hasStatus } from "../../api/client";
import { api } from "../../api/endpoints";
import { proposalQuery, useProposalChange } from "../../api/queries";
import type { DraftItem, PlanMeal } from "../../api/types";
import { Button } from "../../components/Button";
import { Disclaimer } from "../../components/Disclaimer";
import { EditButton } from "../../components/EditButton";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { MealForm } from "../../components/MealForm";
import { Plate } from "../../components/Plate";
import { PortionText } from "../../components/PortionText";
import { Header, Shell } from "../../components/Shell";
import { SwapPanel } from "../../components/SwapPanel";
import { TargetsBar } from "../../components/TargetsBar";
import { pickColors } from "../../lib/foodColors";
import { formatTime } from "../../lib/format";

export function ProposalPage() {
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const proposal = useQuery(proposalQuery);
  const confirm = useMutation({
    mutationFn: api.confirmProposal,
    onSuccess: async () => {
      queryClient.removeQueries({ queryKey: ["day"] });
      await navigate({ to: "/" });
      await queryClient.resetQueries({ queryKey: proposalQuery.queryKey });
    },
  });

  if (hasStatus(proposal.error, 404)) return <Navigate to="/profile" />;
  if (proposal.isPending) return <Loading />;
  if (!proposal.data) return <ErrorMessage error={proposal.error} />;

  const plan = proposal.data;

  return (
    <Shell>
      <Header title="Your plan is ready to review">
        <Link to="/profile" className="flex min-h-11 items-center self-start font-semibold underline">
          Edit profile
        </Link>
      </Header>
      <TargetsBar label="Day total" calories={plan.total.calories} macros={plan.total.macros} targets={plan.targets} />
      <div className="mx-auto flex max-w-3xl flex-col gap-4 px-5 py-7">
        <p className="text-muted">Swap what you do not like and adjust the names and times before you start.</p>
        {plan.meals.map((meal, index) => (
          <ProposalMeal key={meal.id} meal={meal} otherMeals={plan.meals.filter((m) => m !== meal)} startsOpen={index === 0} />
        ))}
        <ErrorMessage error={confirm.error} />
        <Button className="min-h-13 text-lg" disabled={confirm.isPending} onClick={() => confirm.mutate()}>
          Use this plan
        </Button>
        <Disclaimer />
      </div>
    </Shell>
  );
}

function ProposalMeal(props: { meal: PlanMeal; otherMeals: PlanMeal[]; startsOpen: boolean }) {
  const { meal, otherMeals, startsOpen } = props;
  const [isOpen, setIsOpen] = useState(startsOpen);
  const [isEditing, setIsEditing] = useState(false);
  const [swappingId, setSwappingId] = useState<string | null>(null);
  const portions = meal.items.map((item) => item.portion);
  const colors = pickColors(portions);

  const edit = useProposalChange(({ name, time }: { name: string; time: string }) =>
    api.editProposalMeal(meal.id, name, time),
  );
  const swap = useProposalChange(({ itemId, replacement }: { itemId: string; replacement: DraftItem }) =>
    api.swapProposalItem(itemId, replacement),
  );

  return (
    <section aria-label={meal.name} className="rounded-2xl border-2 border-line">
      <h2>
        <button
          type="button"
          aria-expanded={isOpen}
          onClick={() => setIsOpen(!isOpen)}
          className="flex w-full items-center gap-4 p-4 text-left"
        >
          <span className="rounded-full bg-dish p-1">
            <Plate portions={portions} className="w-14 border-4" />
          </span>
          <span className="flex-1">
            <span className="block text-xl">{meal.name}</span>
            <span className="block font-sans text-sm font-normal text-muted">
              {formatTime(meal.time)}, {meal.nutrition.calories} kcal
            </span>
          </span>
          <span aria-hidden="true" className={`text-beet transition-transform ${isOpen ? "rotate-180" : ""}`}>
            ▾
          </span>
        </button>
      </h2>
      {isOpen && (
        <div className="px-4 pb-4">
          {isEditing ? (
            <MealForm
              meal={meal}
              otherMeals={otherMeals}
              isSaving={edit.isPending}
              error={edit.error}
              onSave={(name, time) => edit.mutate({ name, time }, { onSuccess: () => setIsEditing(false) })}
              onCancel={() => setIsEditing(false)}
            />
          ) : (
            <div className="flex justify-end">
              <EditButton label={`Edit name and time of ${meal.name}`} onClick={() => setIsEditing(true)} />
            </div>
          )}
          <ul>
            {meal.items.map((item, index) => (
              <li key={item.id} className="border-b border-line last:border-0">
                <div className="flex min-h-15 items-center gap-3 py-2">
                  <span aria-hidden="true" className="size-4 shrink-0 rounded-full" style={{ background: colors[index] }} />
                  <span className="min-w-0 flex-1">
                    <span className="block font-semibold">{item.portion.name}</span>
                    <PortionText portion={item.portion} />
                  </span>
                  <Button
                    variant="accent"
                    aria-label={`Swap ${item.portion.name}`}
                    aria-expanded={swappingId === item.id}
                    onClick={() => setSwappingId(swappingId === item.id ? null : item.id)}
                  >
                    Swap
                  </Button>
                </div>
                {swappingId === item.id && (
                  <SwapPanel
                    itemId={item.id}
                    portion={item.portion}
                    subject="Proposal"
                    isSaving={swap.isPending}
                    error={swap.error}
                    loadOptions={() => api.suggestProposalSwaps(item.id)}
                    onChoose={(option) =>
                      swap.mutate(
                        { itemId: item.id, replacement: option.portion },
                        { onSuccess: () => setSwappingId(null) },
                      )
                    }
                  />
                )}
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  );
}
