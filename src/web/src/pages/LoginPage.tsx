import { getRouteApi } from "@tanstack/react-router";
import { Disclaimer } from "../components/Disclaimer";
import { ErrorMessage } from "../components/ErrorMessage";

const messages: Record<string, string> = {
  "not-verified": "This Google account has no verified email.",
  failed: "The Google login did not work. Try again.",
};

const route = getRouteApi("/login");

export function LoginPage() {
  const { error } = route.useSearch();

  return (
    <main className="flex min-h-dvh flex-col items-center justify-center gap-6 bg-mango p-6 text-center">
      <h1 className="text-5xl font-extrabold">Nutria</h1>
      <p className="max-w-sm">Your meal plan, made with AI and checked by numbers. Swap foods and log your day.</p>
      <ErrorMessage error={error && (messages[error] ?? messages.failed)} />
      <a
        href="/api/auth/login"
        className="flex min-h-12 items-center rounded-xl bg-beet px-6 font-bold text-white hover:bg-beet-dark"
      >
        Continue with Google
      </a>
      <Disclaimer className="max-w-sm text-eggplant" />
    </main>
  );
}
