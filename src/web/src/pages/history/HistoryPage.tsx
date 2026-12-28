import { useQuery } from "@tanstack/react-query";
import { Link, useNavigate } from "@tanstack/react-router";
import { useState } from "react";
import { historyQuery } from "../../api/queries";
import type { DaySummary } from "../../api/types";
import { Button } from "../../components/Button";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Field, Input } from "../../components/Field";
import { Loading } from "../../components/Loading";
import { Header, Shell } from "../../components/Shell";
import { formatLiters, formatNumber, formatShortDate } from "../../lib/format";

export function HistoryPage() {
  const history = useQuery(historyQuery);
  const navigate = useNavigate();
  const [date, setDate] = useState("");

  return (
    <Shell>
      <Header title="History" />
      <div className="mx-auto flex max-w-3xl flex-col gap-6 px-5 py-7">
        <form
          className="flex items-end gap-2"
          onSubmit={(event) => {
            event.preventDefault();
            if (date) void navigate({ to: "/day/$date", params: { date } });
          }}
        >
          <Field label="Open a day" className="flex-1">
            <Input type="date" value={date} onChange={(event) => setDate(event.target.value)} />
          </Field>
          <Button type="submit" className="min-h-12">
            Open
          </Button>
        </form>
        {history.isPending && <Loading />}
        <ErrorMessage error={history.error} />
        {history.data?.length === 0 && <p className="text-muted">No days logged yet.</p>}
        {!!history.data?.length && (
          <table className="w-full border-collapse text-left">
            <thead>
              <tr className="border-b-2 border-line text-sm text-muted">
                <th className="py-2 font-semibold">Day</th>
                <th className="py-2 font-semibold">Planned</th>
                <th className="py-2 font-semibold">Eaten</th>
              </tr>
            </thead>
            <tbody>
              {history.data.map((day) => (
                <HistoryRow key={day.date} day={day} />
              ))}
            </tbody>
          </table>
        )}
      </div>
    </Shell>
  );
}

function HistoryRow({ day }: { day: DaySummary }) {
  return (
    <tr className="border-b border-line align-top">
      <th scope="row" className="py-3 pr-2 font-semibold">
        <Link
          to="/day/$date"
          params={{ date: day.date }}
          className="flex min-h-11 items-center text-beet underline"
        >
          {formatShortDate(day.date)}
        </Link>
      </th>
      <Totals
        calories={day.targetCalories}
        proteinG={day.targetMacros.proteinG}
        carbsG={day.targetMacros.carbsG}
        fatG={day.targetMacros.fatG}
        waterMl={day.targetWaterMl}
      />
      <Totals calories={day.eaten.calories} {...day.eaten.macros} waterMl={day.waterMl} />
    </tr>
  );
}

function Totals(props: { calories: number; proteinG: number; carbsG: number; fatG: number; waterMl: number }) {
  return (
    <td className="py-3 pr-2 text-sm">
      <span className="block text-base font-bold">{formatNumber(props.calories)} kcal</span>
      <span className="flex flex-col text-muted sm:flex-row sm:gap-3">
        <span>Protein {props.proteinG} g</span>
        <span>Carbs {props.carbsG} g</span>
        <span>Fat {props.fatG} g</span>
      </span>
      <span className="block text-water-dark">{formatLiters(props.waterMl)} of water</span>
    </td>
  );
}
