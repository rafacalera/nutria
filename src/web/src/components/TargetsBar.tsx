import type { Macros, Targets } from "../api/types";
import { formatLiters, formatNumber } from "../lib/format";

interface Props {
  label: string;
  calories: number;
  macros: Macros;
  targets: Targets;
}

export function TargetsBar({ label, calories, macros, targets }: Props) {
  const share = Math.min(100, (calories / targets.calories) * 100);

  return (
    <section aria-label={label} className="flex flex-col gap-3 bg-eggplant px-5 py-4 text-white lg:px-10">
      <div className="flex flex-wrap items-baseline justify-between gap-x-6">
        <p className="font-display text-xl font-bold">
          {formatNumber(calories)} <span className="font-sans text-base font-normal">of {formatNumber(targets.calories)} kcal</span>
        </p>
        <p className="text-sm text-eggplant-soft">
          {label}, water target {formatLiters(targets.waterMl)}
        </p>
      </div>
      <div aria-hidden="true" className="h-2 rounded-full bg-white/20">
        <div className="h-full rounded-full bg-mango transition-[width]" style={{ width: `${share}%` }} />
      </div>
      <dl className="flex flex-wrap gap-x-6 gap-y-1 text-sm">
        <Macro name="Protein" value={macros.proteinG} target={targets.macros.proteinG} />
        <Macro name="Carbs" value={macros.carbsG} target={targets.macros.carbsG} />
        <Macro name="Fat" value={macros.fatG} target={targets.macros.fatG} />
      </dl>
    </section>
  );
}

function Macro({ name, value, target }: { name: string; value: number; target: number }) {
  return (
    <div className="flex gap-1.5">
      <dt className="text-eggplant-soft">{name}</dt>
      <dd className="font-semibold">
        {value} / {target} g
      </dd>
    </div>
  );
}
