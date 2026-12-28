import { useEffect, useState } from "react";

/** Compares by content, because callers usually build a new object on every render. */
export function useDebounced<T>(value: T, delayMs: number): T {
  const [debounced, setDebounced] = useState(value);
  const content = JSON.stringify(value);

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(JSON.parse(content) as T), delayMs);

    return () => clearTimeout(timer);
  }, [content, delayMs]);

  return debounced;
}
