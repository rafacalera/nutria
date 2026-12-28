import { useQuery } from "@tanstack/react-query";
import { Link, Navigate, getRouteApi } from "@tanstack/react-router";
import { useState } from "react";
import { hasStatus } from "../../api/client";
import { TODAY, dayQuery, proposalQuery } from "../../api/queries";
import type { Day } from "../../api/types";
import { Button } from "../../components/Button";
import { Disclaimer } from "../../components/Disclaimer";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { Plate } from "../../components/Plate";
import { Header, Shell } from "../../components/Shell";
import { TargetsBar } from "../../components/TargetsBar";
import { formatDate, formatTime } from "../../lib/format";
import { describeStatus, findCurrentMeal } from "../../lib/meals";
import { ChatPanel } from "../chat/ChatPanel";
import { MealSection } from "./MealSection";
import { OffPlanForm } from "./OffPlanForm";
import { WaterCard } from "./WaterCard";

const pastDayRoute = getRouteApi("/day/$date");

export function PastDayPage() {
  const { date } = pastDayRoute.useParams();
  const day = useQuery(dayQuery(date));

  if (day.isPending) return <Loading />;
  if (!day.data)
    return (
      <Shell>
        <Header title={formatDate(date)} />
        <div className="flex flex-col gap-4 p-5">
          <ErrorMessage error={day.error} />
          <Link to="/history" className="font-semibold text-beet underline">
            Back to history
          </Link>
        </div>
      </Shell>
    );

  return day.data.isToday ? <Navigate to="/" /> : <DayView key={date} queryKey={date} day={day.data} />;
}

export function TodayPage() {
  const day = useQuery({ ...dayQuery(TODAY), refetchOnWindowFocus: "always" });
  const hasNoPlan = hasStatus(day.error, 404);
  const proposal = useQuery({ ...proposalQuery, enabled: hasNoPlan });

  if (day.data) return <DayView key={day.data.date} queryKey={TODAY} day={day.data} />;
  if (hasNoPlan && proposal.data) return <Navigate to="/proposal" />;
  if (hasNoPlan && proposal.isError) return <Navigate to="/profile" />;
  if (day.isPending || hasNoPlan) return <Loading />;

  return (
    <Shell>
      <Header title="Today" />
      <div className="flex flex-col items-start gap-3 p-5">
        <ErrorMessage error={day.error} />
        <Button onClick={() => void day.refetch()}>Try again</Button>
      </div>
    </Shell>
  );
}

function DayView({ queryKey, day }: { queryKey: string; day: Day }) {
  const current = findCurrentMeal(day.meals);
  const [pickedId, setPickedId] = useState<string | null>(null);
  const [isAdding, setIsAdding] = useState(false);
  const meal = day.meals.find((item) => item.id === pickedId) ?? current;

  return (
    <Shell
      aside={
        day.isToday && (
          <aside aria-label="Chat about your plan" className="sticky top-0 hidden h-dvh w-96 shrink-0 bg-dish lg:block">
            <ChatPanel subject="Day" />
          </aside>
        )
      }
    >
      <Header title={formatDate(day.date)}>
        {meal && (
          <div className="flex items-center gap-5 lg:hidden">
            <Plate portions={meal.items.map((item) => item.portion)} className="w-32 shrink-0 border-[12px]" />
            <p>
              <span className="block font-display text-2xl leading-tight font-bold">{meal.name}</span>
              {formatTime(meal.time)}, {meal.nutrition.calories} kcal
            </p>
          </div>
        )}
        <div role="group" aria-label="Meals" className="hidden grid-cols-[repeat(auto-fit,minmax(8.5rem,1fr))] gap-5 lg:grid">
          {day.meals.map((item) => (
            <button
              key={item.id}
              type="button"
              aria-pressed={item === meal}
              onClick={() => setPickedId(item.id)}
              className="group flex flex-col items-center gap-3"
            >
              <Plate portions={item.items.map((entry) => entry.portion)} className="w-full max-w-44 border-[16px]" />
              <span className="rounded-xl px-4 py-1.5 leading-snug group-aria-pressed:bg-eggplant group-aria-pressed:text-white">
                <span className="block font-bold">{item.name}</span>
                <span className="block text-sm">
                  {formatTime(item.time)}, {item.nutrition.calories} kcal
                </span>
              </span>
            </button>
          ))}
        </div>
      </Header>
      <TargetsBar
        label={day.isToday ? "Eaten today" : "Eaten on this day"}
        calories={day.eaten.calories}
        macros={day.eaten.macros}
        targets={day.targets}
      />
      {day.isToday && <WaitingProposal />}
      <div className="flex flex-col gap-8 px-5 py-7 lg:flex-row lg:items-start lg:gap-10 lg:px-10">
        <div className="flex min-w-0 flex-1 flex-col gap-8">
          {meal && <MealSection key={meal.id} queryKey={queryKey} day={day} meal={meal} />}
          <section className="flex flex-col gap-2">
            <h2 className="text-2xl">Meals of the day</h2>
            <ul>
              {day.meals.map((item) => (
                <li key={item.id} className="border-b border-line">
                  <button
                    type="button"
                    aria-current={item === meal}
                    onClick={() => {
                      setPickedId(item.id);
                      window.scrollTo({ top: 0, behavior: "smooth" });
                    }}
                    className="flex min-h-15 w-full items-center gap-3 py-2 text-left aria-[current=true]:font-bold"
                  >
                    <span className="w-12 text-sm text-muted">{formatTime(item.time)}</span>
                    <span className="flex-1">{item.name}</span>
                    <span className="text-sm text-muted">{item.nutrition.calories} kcal</span>
                    <span
                      className={`rounded-full px-3 py-1 text-sm font-semibold ${item.status === "Done" ? "bg-leaf-soft text-leaf" : "bg-beet-soft text-beet-dark"}`}
                    >
                      {describeStatus(item, current)}
                    </span>
                  </button>
                </li>
              ))}
            </ul>
            {isAdding ? (
              <OffPlanForm queryKey={queryKey} date={day.date} onClose={() => setIsAdding(false)} />
            ) : (
              <Button variant="accent" className="mt-2 self-start" onClick={() => setIsAdding(true)}>
                Log an off-plan meal
              </Button>
            )}
          </section>
          <Disclaimer />
        </div>
        <WaterCard queryKey={queryKey} day={day} />
      </div>
    </Shell>
  );
}

function WaitingProposal() {
  const proposal = useQuery(proposalQuery);
  if (!proposal.isSuccess) return null;

  return (
    <p className="border-b border-line px-5 py-3 lg:px-10">
      <Link to="/proposal" className="flex min-h-11 items-center self-start font-semibold text-beet underline">
        Review your new plan
      </Link>
    </p>
  );
}
