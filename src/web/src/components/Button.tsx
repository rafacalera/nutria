import type { ComponentProps } from "react";

const variants = {
  primary: "bg-beet text-white hover:bg-beet-dark",
  outline: "border-2 border-line-strong bg-white text-eggplant hover:border-beet",
  accent: "border-2 border-beet bg-white text-beet hover:bg-beet-soft",
  water: "bg-water text-white hover:bg-water-dark",
  waterOutline: "border-2 border-water text-water-dark hover:bg-white",
};

interface Props extends ComponentProps<"button"> {
  variant?: keyof typeof variants;
}

export function Button({ variant = "primary", className = "", type = "button", ...props }: Props) {
  return (
    <button
      type={type}
      className={`min-h-11 rounded-xl px-4 font-semibold transition-colors disabled:opacity-50 ${variants[variant]} ${className}`}
      {...props}
    />
  );
}
