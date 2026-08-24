import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { useMutation } from "@tanstack/react-query";
import { useState } from "react";
import { apiFetch } from "@/lib/api";
import { AccountShell, Field, Submit } from "./forgot-password";
import { resetPasswordSchema, validate } from "@/lib/validation";

export const Route = createFileRoute("/reset-password")({
  validateSearch: (s: Record<string, unknown>) => ({
    email: String(s.email || ""),
    token: String(s.token || ""),
    tenantSlug: String(s.tenantSlug || ""),
  }),
  component: ResetPassword,
});
function ResetPassword() {
  const search = Route.useSearch();
  const nav = useNavigate();
  const [password, setPassword] = useState("");
  const reset = useMutation({
    mutationFn: () => {
      const body = validate(resetPasswordSchema, {
        email: search.email,
        token: search.token,
        newPassword: password,
      });
      return apiFetch<void>("/api/v1/auth/reset-password", {
        method: "POST",
        body: JSON.stringify(body),
      });
    },
    onSuccess: () => void nav({ to: "/login" }),
  });
  return (
    <AccountShell title="Yeni şifre belirleyin">
      <form
        onSubmit={(e) => {
          e.preventDefault();
          reset.mutate();
        }}
        className="space-y-4"
      >
        <Field label="Yeni şifre" value={password} set={setPassword} type="password" />
        <p className="text-xs text-slate-500">
          En az 12 karakter; büyük/küçük harf, rakam ve özel karakter kullanın.
        </p>
        {reset.error && <p className="text-sm text-red-600">{reset.error.message}</p>}
        <Submit busy={reset.isPending}>Şifreyi değiştir</Submit>
      </form>
      <Link to="/login" className="mt-5 block text-center text-sm font-semibold">
        İptal
      </Link>
    </AccountShell>
  );
}
