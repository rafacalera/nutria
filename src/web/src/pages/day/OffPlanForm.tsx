import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { api } from "../../api/endpoints";
import { foodsQuery, useDayChange } from "../../api/queries";
import type { DraftItem, Food } from "../../api/types";
import { Button } from "../../components/Button";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Field, Input, Select } from "../../components/Field";
import { formatNumber } from "../../lib/format";
import { findMealError } from "../../lib/meals";

const MAXIMUM_RESULTS = 6;

const currentTime = () =>
  new Date().toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" });

const calories = (food: Food, item: DraftItem) => {
  const measure = food.measures.find((candidate) => candidate.name === item.measure)!;

  return Math.round((food.per100.calories * measure.amount * item.quantity) / 100);
};

interface Props {
  queryKey: string;
  date: string;
  onClose: () => void;
}

export function OffPlanForm({ queryKey, date, onClose }: Props) {
  const foods = useQuery(foodsQuery);
  const [name, setName] = useState("Snack");
  const [time, setTime] = useState(currentTime);
  const [search, setSearch] = useState("");
  const [items, setItems] = useState<{ food: Food; draft: DraftItem }[]>([]);
  const [problem, setProblem] = useState<string | null>(null);
  const save = useDayChange(queryKey, (meal: { name: string; time: string; items: DraftItem[] }) =>
    api.addOffPlanMeal(date, meal),
  );

  const term = search.trim().toLowerCase();
  const results = term
    ? (foods.data ?? [])
        .filter((food) => food.name.toLowerCase().includes(term) && !items.some((item) => item.food === food))
        .slice(0, MAXIMUM_RESULTS)
    : [];

  const add = (food: Food) => {
    setItems([...items, { food, draft: { foodCode: food.code, measure: food.measures[0]!.name, quantity: 1 } }]);
    setSearch("");
  };
  const change = (food: Food, patch: Partial<DraftItem>) =>
    setItems(items.map((item) => (item.food === food ? { food, draft: { ...item.draft, ...patch } } : item)));

  return (
    <form
      noValidate
      aria-label="Off-plan meal"
      className="mt-2 flex flex-col gap-4 rounded-2xl bg-panel p-4"
      onSubmit={(event) => {
        event.preventDefault();
        const found =
          findMealError(name, time, []) ??
          (items.length === 0 ? "Add at least one food." : null) ??
          (items.some((item) => !(item.draft.quantity > 0)) ? "Every amount must be above zero." : null);
        setProblem(found);
        if (!found)
          save.mutate(
            { name: name.trim(), time: `${time}:00`, items: items.map((item) => item.draft) },
            { onSuccess: onClose },
          );
      }}
    >
      <div className="flex gap-2">
        <Field label="Name" className="flex-1">
          <Input maxLength={30} value={name} onChange={(event) => setName(event.target.value)} />
        </Field>
        <Field label="Time" className="w-32">
          <Input type="time" value={time} onChange={(event) => setTime(event.target.value)} />
        </Field>
      </div>

      {items.map(({ food, draft }) => (
        <div key={food.code} className="flex flex-wrap items-end gap-2 rounded-xl bg-white p-3">
          <div className="flex w-full items-center justify-between gap-2">
            <p className="font-semibold">
              {food.name} <span className="font-normal text-muted">{formatNumber(calories(food, draft))} kcal</span>
            </p>
            <Button
              variant="outline"
              aria-label={`Remove ${food.name}`}
              onClick={() => setItems(items.filter((item) => item.food !== food))}
            >
              Remove
            </Button>
          </div>
          <Field label="Amount" className="w-24">
            <Input
              type="number"
              min={0.5}
              step={0.5}
              value={Number.isNaN(draft.quantity) ? "" : draft.quantity}
              onChange={(event) => change(food, { quantity: event.target.valueAsNumber })}
            />
          </Field>
          <Field label="Measure" className="flex-1">
            <Select value={draft.measure} onChange={(event) => change(food, { measure: event.target.value })}>
              {food.measures.map((measure) => (
                <option key={measure.name}>{measure.name}</option>
              ))}
            </Select>
          </Field>
        </div>
      ))}

      <Field label="Add a food">
        <Input
          type="search"
          placeholder="Search, for example banana"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
        />
      </Field>
      {results.length > 0 && (
        <ul className="flex flex-col gap-1">
          {results.map((food) => (
            <li key={food.code}>
              <button
                type="button"
                onClick={() => add(food)}
                className="min-h-11 w-full rounded-xl bg-white px-3 text-left font-semibold"
              >
                {food.name}
              </button>
            </li>
          ))}
        </ul>
      )}
      {term && foods.data && results.length === 0 && (
        <p className="text-muted">Nothing found. Pick the closest food from our list.</p>
      )}

      <ErrorMessage error={problem ?? save.error ?? foods.error} />
      <div className="grid grid-cols-2 gap-2">
        <Button variant="outline" onClick={onClose}>
          Cancel
        </Button>
        <Button type="submit" disabled={save.isPending}>
          Save meal
        </Button>
      </div>
    </form>
  );
}
