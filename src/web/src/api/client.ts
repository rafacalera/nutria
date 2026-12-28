export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message);
  }
}

type Method = "GET" | "POST" | "PUT" | "DELETE";

export async function request<T>(method: Method, path: string, body?: unknown): Promise<T> {
  const response = await fetch(`/api/${path}`, {
    method,
    headers: body === undefined ? undefined : { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  }).catch(() => {
    throw new ApiError(0, "No connection to the server. Check your internet and try again.");
  });

  if (!response.ok) throw new ApiError(response.status, await readProblem(response));

  return (response.status === 204 || response.headers.get("Content-Length") === "0"
    ? undefined
    : await response.json()) as T;
}

async function readProblem(response: Response): Promise<string> {
  const problem = (await response.json().catch(() => null)) as { detail?: string } | null;

  return problem?.detail ?? "Something went wrong. Try again.";
}

export const hasStatus = (error: unknown, status: number) => error instanceof ApiError && error.status === status;
