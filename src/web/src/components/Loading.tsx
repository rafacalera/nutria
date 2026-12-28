export function Loading({ children = "Loading…" }: { children?: string }) {
  return (
    <p role="status" className="p-8 text-center text-muted">
      {children}
    </p>
  );
}
