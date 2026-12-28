export function Disclaimer({ className = "text-muted" }: { className?: string }) {
  return (
    <p className={`text-sm ${className}`}>
      Plans and answers are created with AI. They can have mistakes and do not replace a nutritionist or doctor.
    </p>
  );
}
