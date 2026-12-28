export function ErrorMessage({ error }: { error: Error | string | null | undefined }) {
  if (!error) return null;

  return (
    <p role="alert" className="font-semibold text-beet">
      {typeof error === "string" ? error : error.message}
    </p>
  );
}
