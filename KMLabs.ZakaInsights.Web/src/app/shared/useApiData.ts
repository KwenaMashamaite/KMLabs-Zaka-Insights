import { useCallback, useEffect, useState } from "react";

import { ApiError } from "../api/apiClient";

export function useApiData<T>(
  loader: (signal: AbortSignal) => Promise<T>,
  dependencies: readonly unknown[] = [],
) {
  const [data, setData] = useState<T | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [revision, setRevision] = useState(0);
  const reload = useCallback(() => setRevision((current) => current + 1), []);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError("");
    loader(controller.signal)
      .then(setData)
      .catch((caught) => {
        if (!controller.signal.aborted) {
          setError(
            caught instanceof ApiError
              ? caught.message
              : "The page could not load its data.",
          );
        }
      })
      .finally(() => !controller.signal.aborted && setLoading(false));
    return () => controller.abort();
    // The caller controls the dependency list in the same way as useEffect.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [revision, ...dependencies]);

  return { data, setData, error, loading, reload };
}
