import { useState } from "react";
import { api } from "../../api/endpoints";
import { useDayChange, useIsDayChanging } from "../../api/queries";
import type { Day, DayItem, DayMeal, DraftItem, MealStatus, SwapScope } from "../../api/types";
import { Button } from "../../components/Button";
import { EditButton } from "../../components/EditButton";
import { ErrorMessage } from "../../components/ErrorMessage";
import { MealForm } from "../../components/MealForm";
import { PortionText } from "../../components/PortionText";
import { SwapPanel } from "../../components/SwapPanel";
import { pickColors } from "../../lib/foodColors";
import { formatNumber, formatQuantity, formatTime } from "../../lib/format";

const QUANTITY_STEP = 0.5;

export function MealSection({ queryKey, day, meal }: { queryKey: string; day: Day; meal: DayMeal }) {
  const [isEditing, setIsEditing] = useState(false);
  const [openPanel, setOpenPanel] = useState<{ itemId: string; kind: "swap" | "quantity" } | null>(null);
  const [notice, setNotice] = useState("");
  const colors = pickColors(meal.items.map((item) => item.portion));
  const isOffPlan = meal.origin === "OffPlan";

  const setStatus = useDayChange(queryKey, (status: MealStatus) => api.setMealStatus(day.date, meal.id, status));
  const changeItem = useDayChange(queryKey, ({ item, ...change }: { item: DayItem; eaten: boolean; quantity: number }) =>
    api.changeItem(day.date, item.id, change),
  );
  const edit = useDayChange(queryKey, ({ name, time }: { name: string; time: string }) =>
    api.editMeal(day.date, meal.id, name, time),
  );
  const swap = useDayChange(
    queryKey,
    ({ item, replacement, scope }: { item: DayItem; replacement: DraftItem; scope: SwapScope }) =>
      api.swapItem(day.date, item.id, replacement, scope),
  );
  const remove = useDayChange(queryKey, () => api.removeOffPlanMeal(day.date, meal.id));

  const isDayChanging = useIsDayChanging();

  const toggle = (status: MealStatus) => setStatus.mutate(meal.status === status ? "Pending" : status);
  const togglePanel = (itemId: string, kind: "swap" | "quantity") => {
    setNotice("");
    setOpenPanel(openPanel?.itemId === itemId && openPanel.kind === kind ? null : { itemId, kind });
  };

  return (
    <section aria-label={meal.name} className="flex flex-col gap-3">
      {isEditing ? (
        <MealForm
          meal={meal}
          otherMeals={day.meals.filter((other) => other.id !== meal.id && other.origin === "Plan")}
          note="The change applies from today on."
          isSaving={edit.isPending}
          error={edit.error}
          onSave={(name, time) => edit.mutate({ name, time }, { onSuccess: () => setIsEditing(false) })}
          onCancel={() => setIsEditing(false)}
        />
      ) : (
        <div className="flex items-center justify-between gap-3">
          <h2 className="text-[26px] leading-tight">
            {meal.name}, {formatTime(meal.time)}
          </h2>
          {day.isToday && !isOffPlan && (
            <EditButton label={`Edit name and time of ${meal.name}`} onClick={() => setIsEditing(true)} />
          )}
        </div>
      )}

      <ul>
        {meal.items.map((item, index) => (
          <li key={item.id} className="border-b border-line">
            <div className="flex min-h-15 items-center gap-3 py-2">
              <label className="flex size-11 shrink-0 cursor-pointer items-center justify-center">
                <input
                  type="checkbox"
                  aria-label={`I ate ${item.portion.name}`}
                  checked={item.eaten}
                  disabled={isDayChanging}
                  onChange={() =>
                    changeItem.mutate({ item, eaten: !item.eaten, quantity: item.portion.quantity })
                  }
                  className="size-6 accent-leaf"
                />
              </label>
              <span aria-hidden="true" className="size-4 shrink-0 rounded-full" style={{ background: colors[index] }} />
              <button
                type="button"
                aria-expanded={openPanel?.itemId === item.id && openPanel.kind === "quantity"}
                aria-label={`Change the amount of ${item.portion.name}, ${formatQuantity(item.portion)}`}
                onClick={() => togglePanel(item.id, "quantity")}
                className="min-h-11 min-w-0 flex-1 text-left"
              >
                <span className="block font-semibold">{item.portion.name}</span>
                <PortionText portion={item.portion} />
                <PlannedText item={item} />
              </button>
              {!isOffPlan && (
                <Button
                  variant="accent"
                  aria-label={`Swap ${item.portion.name}`}
                  aria-expanded={openPanel?.itemId === item.id && openPanel.kind === "swap"}
                  onClick={() => togglePanel(item.id, "swap")}
                >
                  Swap
                </Button>
              )}
            </div>
            {openPanel?.itemId === item.id && openPanel.kind === "quantity" && (
              <QuantityStepper
                item={item}
                isSaving={isDayChanging}
                onChange={(quantity) => changeItem.mutate({ item, eaten: item.eaten, quantity })}
              />
            )}
            {openPanel?.itemId === item.id && openPanel.kind === "swap" && (
              <SwapPanel
                itemId={item.id}
                portion={item.portion}
                subject="Day"
                canChangePlan={day.isToday && item.isInPlan}
                isSaving={swap.isPending}
                error={swap.error}
                loadOptions={() => api.suggestSwaps(day.date, item.id)}
                onChoose={(option, scope) =>
                  swap.mutate(
                    { item, replacement: option.portion, scope },
                    {
                      onSuccess: () => {
                        setOpenPanel(null);
                        setNotice(
                          `${option.portion.name} is in ${scope === "Plan" ? "your plan from today on" : "for this day only"}.`,
                        );
                      },
                    },
                  )
                }
              />
            )}
          </li>
        ))}
      </ul>

      {notice && (
        <p role="status" className="text-muted">
          {notice}
        </p>
      )}
      <ErrorMessage error={setStatus.error ?? changeItem.error ?? remove.error} />

      {isOffPlan ? (
        <Button variant="outline" className="self-start" disabled={remove.isPending} onClick={() => remove.mutate(undefined)}>
          Remove this meal
        </Button>
      ) : (
        <div className="flex gap-2">
          <button
            type="button"
            aria-pressed={meal.status === "Done"}
            disabled={setStatus.isPending}
            onClick={() => toggle("Done")}
            className="min-h-13 flex-1 rounded-xl bg-beet px-4 font-bold text-white aria-pressed:bg-leaf"
          >
            {meal.status === "Done" ? "Eaten ✓" : "I ate it"}
          </button>
          <Button
            variant="outline"
            aria-pressed={meal.status === "Skipped"}
            disabled={setStatus.isPending}
            onClick={() => toggle("Skipped")}
          >
            {meal.status === "Skipped" ? "Undo skip" : "Skip"}
          </Button>
        </div>
      )}
    </section>
  );
}

function PlannedText({ item }: { item: DayItem }) {
  const { planned, portion } = item;
  if (!planned || (planned.foodCode === portion.foodCode && planned.quantity === portion.quantity)) return null;

  return (
    <span className="block text-sm text-muted">
      Planned: {planned.name}, {formatQuantity(planned)}, {planned.nutrition.calories} kcal
    </span>
  );
}

function QuantityStepper(props: { item: DayItem; isSaving: boolean; onChange: (quantity: number) => void }) {
  const { item, isSaving, onChange } = props;
  const { quantity, measureLabel, name } = item.portion;

  return (
    <div className="my-3 flex items-center gap-3 rounded-2xl bg-panel p-4">
      <Button
        variant="outline"
        aria-label={`Less ${name}`}
        disabled={isSaving || quantity <= QUANTITY_STEP}
        onClick={() => onChange(quantity - QUANTITY_STEP)}
      >
        −
      </Button>
      <span aria-live="polite" className="min-w-32 text-center font-semibold">
        {formatNumber(quantity)} {measureLabel}
      </span>
      <Button
        variant="outline"
        aria-label={`More ${name}`}
        disabled={isSaving}
        onClick={() => onChange(quantity + QUANTITY_STEP)}
      >
        +
      </Button>
    </div>
  );
}
