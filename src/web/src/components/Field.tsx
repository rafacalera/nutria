import type { ComponentProps, ReactNode } from "react";

const control =
  "h-12 w-full min-w-0 rounded-xl border-2 border-line-strong bg-white px-3 text-base font-semibold text-eggplant";

export function Field({ label, children, className = "" }: { label: string; children: ReactNode; className?: string }) {
  return (
    <label className={`flex min-w-0 flex-col gap-1.5 text-[15px] font-bold ${className}`}>
      {label}
      {children}
    </label>
  );
}

export const Input = (props: ComponentProps<"input">) => <input className={control} {...props} />;

export const Select = (props: ComponentProps<"select">) => <select className={control} {...props} />;
