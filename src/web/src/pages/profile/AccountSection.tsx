import { useMutation } from "@tanstack/react-query";
import { useState } from "react";
import { api } from "../../api/endpoints";
import type { User } from "../../api/types";
import { Button } from "../../components/Button";
import { ErrorMessage } from "../../components/ErrorMessage";

const leave = () => window.location.assign("/login");

export function AccountSection({ user }: { user: User }) {
  const [isConfirming, setIsConfirming] = useState(false);
  const logOut = useMutation({ mutationFn: api.logOut, onSuccess: leave });
  const deleteData = useMutation({
    mutationFn: async () => {
      await api.deleteData();
      await api.logOut();
    },
    onSuccess: leave,
  });

  return (
    <section className="mx-auto flex max-w-2xl flex-col gap-3 border-t border-line px-5 py-7">
      <h2 className="text-2xl">Account</h2>
      <p className="text-muted">
        {user.name}, {user.email}
      </p>
      {isConfirming ? (
        <div className="flex flex-col gap-3 rounded-2xl bg-panel p-4">
          <p>
            This deletes your profile, plans, day logs, and chat for good. It cannot be undone.
          </p>
          <div className="flex flex-wrap gap-2">
            <Button variant="outline" onClick={() => setIsConfirming(false)}>
              Keep my data
            </Button>
            <Button disabled={deleteData.isPending} onClick={() => deleteData.mutate()}>
              Delete for good
            </Button>
          </div>
        </div>
      ) : (
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" onClick={() => logOut.mutate()}>
            Log out
          </Button>
          <Button variant="accent" onClick={() => setIsConfirming(true)}>
            Delete all my data
          </Button>
        </div>
      )}
      <ErrorMessage error={logOut.error ?? deleteData.error} />
    </section>
  );
}
