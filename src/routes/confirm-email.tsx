import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/api";
import { AccountShell } from "./forgot-password";
import { emailTokenSchema, isValid } from "@/lib/validation";

export const Route = createFileRoute("/confirm-email")({
  validateSearch: (s: Record<string, unknown>) => ({
    email: String(s.email || ""),
    token: String(s.token || ""),
  }),
  component: ConfirmEmail,
});
function ConfirmEmail() {
  const search = Route.useSearch();
  const validLink = isValid(emailTokenSchema, search);
  const confirm = useQuery({
    queryKey: ["confirm-email", search.email, search.token],
    queryFn: () =>
      apiFetch<void>("/api/v1/auth/email-confirmation/confirm", {
        method: "POST",
        body: JSON.stringify(search),
      }),
    enabled: validLink,
  });
  return (
    <AccountShell title="E-posta doğrulama">
      <p className="text-sm">
        {!validLink
          ? "Bağlantı geçersiz veya eksik. Yeni bir doğrulama e-postası isteyin."
          : confirm.isPending
            ? "Doğrulanıyor…"
            : confirm.isSuccess
              ? "E-posta adresiniz doğrulandı."
              : "Bağlantı geçersiz veya süresi dolmuş."}
      </p>
      <Link to="/login" className="mt-5 block text-center font-semibold">
        Girişe dön
      </Link>
    </AccountShell>
  );
}
