const DEFAULT_API_BASE_URL = import.meta.env.DEV ? "http://localhost:5257" : "";
const API_BASE_URL = (import.meta.env.VITE_API_URL ?? DEFAULT_API_BASE_URL).replace(/\/$/, "");

type ProblemDetails = {
  title?: string;
  detail?: string;
  status?: number;
  traceId?: string;
  errors?: Record<string, string[]>;
  message?: string;
};

export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly traceId?: string,
    public readonly validationErrors?: Record<string, string[]>,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

let csrfToken: string | null = null;
let csrfPromise: Promise<string> | null = null;

async function getCsrfToken(force = false): Promise<string> {
  if (!force && csrfToken) return csrfToken;
  if (!force && csrfPromise) return csrfPromise;

  csrfPromise = fetch(`${API_BASE_URL}/api/v1/auth/csrf`, {
    credentials: "include",
    headers: { Accept: "application/json" },
  })
    .then(async (response) => {
      if (!response.ok) throw await toApiError(response);
      const payload = (await response.json()) as { token: string };
      csrfToken = payload.token;
      return payload.token;
    })
    .finally(() => {
      csrfPromise = null;
    });

  return csrfPromise;
}

async function toApiError(response: Response): Promise<ApiError> {
  let problem: ProblemDetails = {};
  try {
    problem = (await response.json()) as ProblemDetails;
  } catch {
    // Non-JSON upstream errors still become a stable ApiError.
  }
  const validationMessage = problem.errors
    ? Object.values(problem.errors).flat().join(" ")
    : undefined;
  return new ApiError(
    validationMessage ||
      problem.message ||
      problem.detail ||
      problem.title ||
      "İstek tamamlanamadı.",
    response.status,
    problem.traceId,
    problem.errors,
  );
}

export async function apiFetch<T>(
  path: string,
  init: RequestInit & { csrf?: boolean } = {},
): Promise<T> {
  const method = (init.method ?? "GET").toUpperCase();
  const needsCsrf = init.csrf ?? !["GET", "HEAD", "OPTIONS"].includes(method);
  const headers = new Headers(init.headers);
  headers.set("Accept", "application/json");
  if (init.body && !headers.has("Content-Type")) headers.set("Content-Type", "application/json");
  if (needsCsrf) headers.set("X-CSRF-TOKEN", await getCsrfToken());

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    headers,
    credentials: "include",
  });

  if (!response.ok) {
    const error = await toApiError(response);
    if (needsCsrf && error.status === 400 && /antiforgery/i.test(error.message)) {
      headers.set("X-CSRF-TOKEN", await getCsrfToken(true));
      const retry = await fetch(`${API_BASE_URL}${path}`, {
        ...init,
        headers,
        credentials: "include",
      });
      if (!retry.ok) throw await toApiError(retry);
      if (retry.status === 204) return undefined as T;
      return (await retry.json()) as T;
    }
    throw error;
  }

  if (response.status === 204) return undefined as T;
  return (await response.json()) as T;
}

export function publicApiFetch<T>(path: string, init: RequestInit = {}): Promise<T> {
  return apiFetch<T>(path, { ...init, csrf: false });
}

export function resetCsrfToken() {
  csrfToken = null;
}

export function getApiBaseUrl() {
  return API_BASE_URL;
}
