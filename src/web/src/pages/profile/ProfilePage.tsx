import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { useState } from "react";
import { hasStatus } from "../../api/client";
import { api } from "../../api/endpoints";
import { profileQuery, proposalQuery, userQuery } from "../../api/queries";
import type { Profile, ProfileRequest, User } from "../../api/types";
import { Button } from "../../components/Button";
import { Choice } from "../../components/Choice";
import { Disclaimer } from "../../components/Disclaimer";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Field, Input, Select } from "../../components/Field";
import { Loading } from "../../components/Loading";
import { Header, Shell } from "../../components/Shell";
import { formatLiters, formatNumber } from "../../lib/format";
import { useDebounced } from "../../lib/useDebounced";
import { AccountSection } from "./AccountSection";
import { GeneratingScreen } from "./GeneratingScreen";
import {
  activities,
  blockReasons,
  emptyForm,
  goals,
  isSameProfile,
  restrictions,
  sexes,
  toForm,
  toRequest,
} from "./profileForm";

const PREVIEW_DELAY_MS = 300;

export function ProfilePage() {
  const user = useQuery(userQuery);
  const profile = useQuery(profileQuery);
  const isNew = hasStatus(profile.error, 404);

  if (user.isPending || profile.isPending) return <Loading />;
  if (!user.data || (!profile.data && !isNew))
    return (
      <Shell>
        <Header title="Your profile" />
        <div className="p-5">
          <ErrorMessage error={user.error ?? profile.error} />
        </div>
      </Shell>
    );

  return <ProfileEditor user={user.data} saved={profile.data} />;
}

function ProfileEditor({ user, saved }: { user: User; saved: Profile | undefined }) {
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const [form, setForm] = useState(() => (saved ? toForm(saved) : emptyForm));
  const [hasConsent, setHasConsent] = useState(user.hasConsent);
  const request = toRequest(form);
  const previewed = useDebounced(hasConsent ? request : null, PREVIEW_DELAY_MS);

  const preview = useQuery({
    queryKey: ["preview", previewed],
    queryFn: () => api.previewProfile(previewed!),
    enabled: previewed !== null,
    placeholderData: keepPreviousData,
    retry: false,
  });

  const generate = useMutation({
    mutationFn: async (profile: ProfileRequest) => {
      if (!user.hasConsent) {
        await api.acceptConsent(user.consentTextVersion);
        queryClient.setQueryData(userQuery.queryKey, { ...user, hasConsent: true });
      }
      if (!isSameProfile(saved, profile)) {
        queryClient.setQueryData(profileQuery.queryKey, await api.saveProfile(profile));
      }

      return api.generatePlan();
    },
    onSuccess: (plan) => {
      queryClient.setQueryData(proposalQuery.queryKey, plan);
      void navigate({ to: "/proposal" });
    },
  });

  const change = (patch: Partial<typeof form>) => setForm((current) => ({ ...current, ...patch }));
  const block = findBlock();
  const targets = request && hasConsent ? preview.data?.targets : undefined;

  function findBlock(): string | null {
    if (!request) return "Fill in sex, birth date, height, and weight.";
    if (!hasConsent) return blockReasons.MissingConsent;
    if (preview.error) return preview.error.message;

    return preview.data?.planBlock ? blockReasons[preview.data.planBlock] : null;
  }

  if (generate.isPending) return <GeneratingScreen />;

  return (
    <Shell>
      <Header title="Your profile" />
      <form
        noValidate
        className="mx-auto flex max-w-2xl flex-col gap-7 px-5 py-7"
        onSubmit={(event) => {
          event.preventDefault();
          if (request && !block) generate.mutate(request);
        }}
      >
        <section className="flex flex-col gap-3">
          <h2 className="text-2xl">What is your goal?</h2>
          <Choice
            label="Goal"
            columns="grid-cols-2"
            options={goals}
            isSelected={(goal) => goal === form.goal}
            onSelect={(goal) => change({ goal })}
          />
        </section>

        <section className="flex flex-col gap-4">
          <h2 className="text-2xl">About you</h2>
          <Choice
            label="Sex"
            columns="grid-cols-2"
            options={sexes}
            isSelected={(sex) => sex === form.sex}
            onSelect={(sex) => change({ sex })}
          />
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
            <Field label="Birth date" className="col-span-2 sm:col-span-1">
              <Input type="date" value={form.birthDate} onChange={(event) => change({ birthDate: event.target.value })} />
            </Field>
            <Field label="Height, cm">
              <Input
                inputMode="decimal"
                value={form.heightCm}
                onChange={(event) => change({ heightCm: event.target.value })}
              />
            </Field>
            <Field label="Weight, kg">
              <Input
                inputMode="decimal"
                value={form.weightKg}
                onChange={(event) => change({ weightKg: event.target.value })}
              />
            </Field>
          </div>
          <Field label="Exercise">
            <Select
              value={form.activity}
              onChange={(event) => change({ activity: event.target.value as typeof form.activity })}
            >
              {activities.map((activity) => (
                <option key={activity.value} value={activity.value}>
                  {activity.label}
                </option>
              ))}
            </Select>
          </Field>
        </section>

        <section className="flex flex-col gap-3">
          <h2 className="text-2xl">Meals per day</h2>
          <Choice
            label="Meals per day"
            columns="grid-cols-5"
            options={[2, 3, 4, 5, 6].map((value) => ({ value, label: String(value) }))}
            isSelected={(meals) => meals === form.mealsPerDay}
            onSelect={(mealsPerDay) => change({ mealsPerDay })}
          />
        </section>

        <section className="flex flex-col gap-3">
          <h2 className="text-2xl">What you do not eat</h2>
          <Choice
            label="Restrictions"
            options={restrictions}
            isSelected={(restriction) => form.restrictions.includes(restriction)}
            onSelect={(restriction) =>
              change({
                restrictions: form.restrictions.includes(restriction)
                  ? form.restrictions.filter((item) => item !== restriction)
                  : [...form.restrictions, restriction],
              })
            }
          />
          <p className="text-sm text-muted">
            We follow the ingredients, not traces. With a severe allergy, always check the label.
          </p>
        </section>

        {!user.hasConsent && (
          <label className="flex items-start gap-3 rounded-2xl bg-panel p-4">
            <input
              type="checkbox"
              checked={hasConsent}
              onChange={(event) => setHasConsent(event.target.checked)}
              className="mt-0.5 size-6 shrink-0 accent-beet"
            />
            <span>
              I authorize the use of my health data to create and adjust my meal plan. My body data, goal, and
              restrictions are sent to an AI provider, without my name or email. I can delete everything whenever I want.
            </span>
          </label>
        )}

        <section aria-live="polite" className="flex flex-col gap-3 rounded-2xl bg-eggplant p-5 text-white">
          {targets && (
            <p className="font-display text-2xl font-bold">
              {formatNumber(targets.calories)} kcal
              <span className="font-sans text-base font-normal text-eggplant-soft">
                {" "}
                a day and at least {formatLiters(targets.waterMl)} of water, estimated
              </span>
            </p>
          )}
          {block && <p>{block}</p>}
          {generate.error && (
            <p role="alert" className="font-semibold text-mango">
              {generate.error.message}
            </p>
          )}
          <Button type="submit" disabled={block !== null || !targets} className="min-h-13 text-lg">
            {generate.error ? "Try again" : "Generate my plan"}
          </Button>
          <Disclaimer className="text-eggplant-soft" />
        </section>
      </form>
      <AccountSection user={user} />
    </Shell>
  );
}
