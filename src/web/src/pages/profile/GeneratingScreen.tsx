import { Disclaimer } from "../../components/Disclaimer";

export function GeneratingScreen() {
  return (
    <main className="flex min-h-dvh flex-col items-center justify-center gap-6 bg-mango p-6 text-center">
      <span
        aria-hidden="true"
        className="size-40 animate-spin rounded-full border-[16px] border-white bg-[conic-gradient(var(--color-beet)_0_35%,var(--color-leaf)_35%_65%,var(--color-eggplant)_65%)] bg-clip-padding [animation-duration:6s]"
      />
      <h1 className="text-3xl font-extrabold">Building your plan</h1>
      <p role="status" className="max-w-sm">
        The AI picks the foods and we check calories, macros, and restrictions. It can take a few minutes. Keep this page
        open.
      </p>
      <Disclaimer className="max-w-sm text-eggplant" />
    </main>
  );
}
