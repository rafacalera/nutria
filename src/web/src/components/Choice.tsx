interface Props<T extends string | number> {
  label: string;
  options: { value: T; label: string }[];
  isSelected: (value: T) => boolean;
  onSelect: (value: T) => void;
  columns?: string;
}

export function Choice<T extends string | number>({ label, options, isSelected, onSelect, columns }: Props<T>) {
  return (
    <div role="group" aria-label={label} className={columns ? `grid gap-2 ${columns}` : "flex flex-wrap gap-2"}>
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          aria-pressed={isSelected(option.value)}
          onClick={() => onSelect(option.value)}
          className="min-h-11 rounded-xl border-2 border-line-strong bg-white px-4 font-semibold aria-pressed:border-eggplant aria-pressed:bg-eggplant aria-pressed:text-white"
        >
          {option.label}
        </button>
      ))}
    </div>
  );
}
