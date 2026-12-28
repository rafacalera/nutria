import { render } from "@testing-library/react";
import { vi } from "vitest";
import { createApp } from "../App";

interface Call {
  route: string;
  body: unknown;
}

type Answer = unknown | ((body: never) => unknown);

export const problem = (status: number, detail: string) =>
  new Response(JSON.stringify({ status, detail }), { status });

/** Replaces the network with fixed answers by route, such as "GET users/me", and records the calls. */
export function openApp(path: string, answers: Record<string, Answer>) {
  const calls: Call[] = [];

  vi.stubGlobal("scrollTo", () => {});
  vi.stubGlobal("fetch", async (url: string, init: RequestInit = {}) => {
    const route = `${init.method} ${url.replace("/api/", "")}`;
    const body: unknown = init.body ? JSON.parse(init.body as string) : undefined;
    calls.push({ route, body });

    if (!(route in answers)) return problem(404, `No answer for ${route}`);
    const answer = answers[route];
    const value: unknown = typeof answer === "function" ? await answer(body as never) : answer;
    if (value instanceof Response) return value;

    return value === undefined ? new Response(null, { status: 204 }) : Response.json(value);
  });

  window.history.replaceState(null, "", path);
  render(createApp());

  return { calls, bodyOf: (route: string) => calls.find((call) => call.route === route)?.body };
}
