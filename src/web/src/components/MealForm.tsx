import { useState } from "react";
import { findMealError } from "../lib/meals";
import { formatTime } from "../lib/format";
import { Button } from "./Button";
import { ErrorMessage } from "./ErrorMessage";
import { Field, Input } from "./Field";

interface Props {
  meal: { name: string; time: string };
  otherMeals: { name: string; time: string }[];
  note?: string;
  isSaving: boolean;
  error: Error | null;
  onSave: (name: string, time: string) => void;
  onCancel: () => void;
}

export function MealForm({ meal, otherMeals, note, isSaving, error, onSave, onCancel }: Props) {
  const [name, setName] = useState(meal.name);
  const [time, setTime] = useState(formatTime(meal.time));
  const [problem, setProblem] = useState<string | null>(null);

  return (
    <form
      noValidate
      className="flex max-w-md flex-col gap-3 pb-4"
      onSubmit={(event) => {
        event.preventDefault();
        const found = findMealError(name, time, otherMeals);
        setProblem(found);
        if (!found) onSave(name.trim(), `${time}:00`);
      }}
    >
      <div className="flex gap-2">
        <Field label="Name" className="flex-1">
          <Input maxLength={30} value={name} onChange={(event) => setName(event.target.value)} />
        </Field>
        <Field label="Time" className="w-32">
          <Input type="time" value={time} onChange={(event) => setTime(event.target.value)} />
        </Field>
      </div>
      <ErrorMessage error={problem ?? error} />
      {note && <p className="text-sm text-muted">{note}</p>}
      <div className="grid grid-cols-2 gap-2">
        <Button variant="outline" onClick={onCancel}>
          Cancel
        </Button>
        <Button type="submit" disabled={isSaving}>
          Save
        </Button>
      </div>
    </form>
  );
}
