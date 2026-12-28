export function EditButton({ label, onClick }: { label: string; onClick: () => void }) {
  return (
    <button
      type="button"
      aria-label={label}
      onClick={onClick}
      className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-beet-soft text-beet"
    >
      <svg
        aria-hidden="true"
        width="20"
        height="20"
        viewBox="0 0 20 20"
        fill="none"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
        strokeLinejoin="round"
      >
        <path d="M4 16 4.8 12.4 13 4.2A1.7 1.7 0 0 1 15.8 7L7.6 15.2ZM11.5 5.7l2.8 2.8" />
      </svg>
    </button>
  );
}
