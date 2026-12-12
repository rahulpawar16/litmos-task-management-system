"use client";

import { useEffect, useState } from "react";
import { ApiError } from "@/services/errors";

interface Settled<T> {
  key: string;
  data?: T;
  error?: ApiError;
}

export interface AsyncState<T> {
  data: T | undefined;
  error: ApiError | undefined;
  isLoading: boolean;
  reload: () => void;
}

/**
 * Runs `load` whenever `key` changes (or `reload` is called), cancelling the previous request.
 * `key` must encode every input `load` depends on; loading is derived from it so no state is set synchronously in the effect.
 */
export function useAsync<T>(load: (signal: AbortSignal) => Promise<T>, key: string): AsyncState<T> {
  const [reloads, setReloads] = useState(0);
  const [settled, setSettled] = useState<Settled<T> | null>(null);
  const requestKey = `${key}#${reloads}`;

  useEffect(() => {
    const controller = new AbortController();
    load(controller.signal).then(
      (data) => {
        if (!controller.signal.aborted) setSettled({ key: requestKey, data });
      },
      (cause: unknown) => {
        if (controller.signal.aborted) return;
        const error =
          cause instanceof ApiError
            ? cause
            : new ApiError({ status: 0, code: "unknown_error", message: "Something went wrong." });
        setSettled({ key: requestKey, error });
      },
    );
    return () => controller.abort();
    // `load` is a fresh closure each render; `requestKey` is the declared identity of its inputs.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [requestKey]);

  const current = settled?.key === requestKey ? settled : null;
  return {
    data: current?.data,
    error: current?.error,
    isLoading: current === null,
    reload: () => setReloads((n) => n + 1),
  };
}
