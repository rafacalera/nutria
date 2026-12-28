import { api } from "../../api/endpoints";
import { useDayChange } from "../../api/queries";
import type { Day } from "../../api/types";
import { Button } from "../../components/Button";
import { ErrorMessage } from "../../components/ErrorMessage";
import { formatLiters } from "../../lib/format";

const GLASS_ML = 200;

export function WaterCard({ queryKey, day }: { queryKey: string; day: Day }) {
  const add = useDayChange(queryKey, () => api.addWater(day.date, GLASS_ML));
  const undo = useDayChange(queryKey, () => api.undoWater(day.date));
  const glasses = Math.ceil(day.targets.waterMl / GLASS_ML);
  const full = Math.floor(day.waterMl / GLASS_ML);

  return (
    <section aria-label="Water" className="flex flex-col gap-4 rounded-2xl bg-water-soft p-5 lg:w-72 lg:shrink-0">
      <h2 className="text-[26px] leading-tight">Water</h2>
      <p aria-live="polite" className="font-semibold text-water-dark">
        {formatLiters(day.waterMl)} of at least {formatLiters(day.targets.waterMl)}
      </p>
      <div aria-hidden="true" className="grid grid-cols-7 gap-x-1.5 gap-y-2">
        {Array.from({ length: glasses }, (_, index) => (
          <span
            key={index}
            className={`h-10 rounded-t-xs rounded-b-lg border-2 border-t-0 border-water transition-colors ${index < full ? "bg-water" : "bg-white"}`}
          />
        ))}
      </div>
      <Button variant="water" onClick={() => add.mutate(undefined)}>
        Drank a glass, {GLASS_ML} ml
      </Button>
      <Button
        variant="waterOutline"
        disabled={day.waterMl === 0 || undo.isPending}
        onClick={() => undo.mutate(undefined)}
      >
        Undo
      </Button>
      <ErrorMessage error={add.error ?? undo.error} />
    </section>
  );
}
