import { useQuery } from "@tanstack/react-query";
import { getRouteApi } from "@tanstack/react-router";
import { TODAY, dayQuery } from "../../api/queries";
import { ErrorMessage } from "../../components/ErrorMessage";
import { Loading } from "../../components/Loading";
import { BottomNav, Header } from "../../components/Shell";
import { ChatPanel } from "./ChatPanel";

const route = getRouteApi("/chat");

export function ChatPage() {
  const { about = "Day", draft } = route.useSearch();
  const isAboutDay = about === "Day";
  const day = useQuery({ ...dayQuery(TODAY), enabled: isAboutDay });

  return (
    <div className="flex h-dvh flex-col">
      <Header title={isAboutDay ? "Chat" : "Chat about your proposal"} />
      <main className="mx-auto min-h-0 w-full max-w-2xl flex-1">
        {isAboutDay && day.isPending ? (
          <Loading />
        ) : isAboutDay && day.error ? (
          <div className="p-5">
            <ErrorMessage error={day.error} />
          </div>
        ) : (
          <ChatPanel subject={about} initialDraft={draft} hasTitle={false} />
        )}
      </main>
      <BottomNav />
    </div>
  );
}
