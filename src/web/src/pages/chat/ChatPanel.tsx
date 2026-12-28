import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState } from "react";
import { api } from "../../api/endpoints";
import { messagesQuery } from "../../api/queries";
import type { ChatSubject } from "../../api/types";
import { Disclaimer } from "../../components/Disclaimer";
import { ErrorMessage } from "../../components/ErrorMessage";
import { SuggestedSwapActions } from "./SuggestedSwapActions";

const questions: Record<ChatSubject, string[]> = {
  Day: ["What can I eat with what is left today?", "Swap the protein of my next meal", "Why this much water?"],
  Proposal: ["Why did you pick these foods?", "Suggest a cheaper dinner"],
};

interface Props {
  subject: ChatSubject;
  initialDraft?: string;
  hasTitle?: boolean;
}

export function ChatPanel({ subject, initialDraft = "", hasTitle = true }: Props) {
  const queryClient = useQueryClient();
  const messages = useQuery(messagesQuery);
  const [draft, setDraft] = useState(initialDraft);
  const threadRef = useRef<HTMLDivElement>(null);

  const send = useMutation({
    mutationFn: (text: string) => api.sendMessage(text, subject),
    onSuccess: (added) => queryClient.setQueryData(messagesQuery.queryKey, (current) => [...(current ?? []), ...added]),
    onError: (_, text) => setDraft(text),
  });

  const count = messages.data?.length ?? 0;
  useEffect(() => {
    const thread = threadRef.current;
    if (thread) thread.scrollTop = thread.scrollHeight;
  }, [count, send.isPending]);

  const ask = (text: string) => {
    if (!text.trim() || send.isPending) return;
    setDraft("");
    send.mutate(text.trim());
  };

  return (
    <div className="flex h-full flex-col gap-4 px-5 pt-5 pb-4">
      {hasTitle && <h2 className="text-[26px] leading-tight">Questions about your plan</h2>}
      <div ref={threadRef} aria-live="polite" className="flex min-h-0 flex-1 flex-col gap-4 overflow-y-auto">
        <ErrorMessage error={messages.error} />
        {messages.data?.map((message) =>
          message.author === "User" ? (
            <UserBubble key={message.id} text={message.text} />
          ) : (
            <div key={message.id} className="flex max-w-sm flex-col gap-2.5">
              <p className="whitespace-pre-line">{message.text}</p>
              {message.suggestedSwap && <SuggestedSwapActions swap={message.suggestedSwap} />}
            </div>
          ),
        )}
        {send.isPending && (
          <>
            <UserBubble text={send.variables} />
            <p role="status" className="text-muted">
              Thinking…
            </p>
          </>
        )}
      </div>
      <ErrorMessage error={send.error} />
      {count === 0 && !send.isPending && (
        <div className="flex flex-wrap gap-2">
          {questions[subject].map((question) => (
            <button
              key={question}
              type="button"
              onClick={() => ask(question)}
              className="min-h-11 rounded-full bg-[#ebd9e5] px-4 py-2 text-left text-[15px] font-semibold text-beet-dark"
            >
              {question}
            </button>
          ))}
        </div>
      )}
      <form
        className="flex gap-2"
        onSubmit={(event) => {
          event.preventDefault();
          ask(draft);
        }}
      >
        <input
          aria-label="Your question"
          placeholder="Ask about your plan"
          maxLength={1000}
          value={draft}
          onChange={(event) => setDraft(event.target.value)}
          className="h-13 min-w-0 flex-1 rounded-xl border-2 border-line-strong bg-white px-3.5"
        />
        <button
          type="submit"
          aria-label="Send"
          disabled={send.isPending}
          className="flex size-13 items-center justify-center rounded-xl bg-beet text-white disabled:opacity-50"
        >
          <svg
            aria-hidden="true"
            width="22"
            height="22"
            viewBox="0 0 22 22"
            fill="none"
            stroke="currentColor"
            strokeWidth="2.4"
            strokeLinecap="round"
            strokeLinejoin="round"
          >
            <path d="M11 18V4M5 10l6-6 6 6" />
          </svg>
        </button>
      </form>
      <Disclaimer />
    </div>
  );
}

function UserBubble({ text }: { text: string }) {
  return (
    <p className="max-w-[80%] self-end rounded-[18px] rounded-br-sm bg-eggplant px-4 py-2.5 whitespace-pre-line text-white">
      {text}
    </p>
  );
}
