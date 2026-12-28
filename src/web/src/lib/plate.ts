const GAP_DEGREES = 2;

/** Draws the plate as a pie chart of the calories of each item, with a white gap between slices. */
export function plateBackground(slices: { color: string; calories: number }[]): string {
  const visible = slices.filter((slice) => slice.calories > 0);
  const total = visible.reduce((sum, slice) => sum + slice.calories, 0);
  if (total === 0) return "var(--color-dish)";
  if (visible.length === 1) return visible[0]!.color;

  let end = 0;
  const stops = visible.flatMap(({ color, calories }) => {
    const start = end;
    end += (calories / total) * 360;
    const gap = Math.min(GAP_DEGREES, (end - start) / 4);

    return [
      `#fff ${start.toFixed(1)}deg ${(start + gap).toFixed(1)}deg`,
      `${color} ${(start + gap).toFixed(1)}deg ${(end - gap).toFixed(1)}deg`,
      `#fff ${(end - gap).toFixed(1)}deg ${end.toFixed(1)}deg`,
    ];
  });

  return `conic-gradient(${stops.join(", ")})`;
}
