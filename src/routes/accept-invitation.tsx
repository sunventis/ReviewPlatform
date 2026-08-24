import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { useMutation } from "@tanstack/react-query";
import { useState } from "react";
import { apiFetch } from "@/lib/api";
import { AccountShell, Field, Submit } from "./forgot-password";
import { invitationAcceptanceSchema, validate } from "@/lib/validation";

export const Route = createFileRoute("/accept-invitation")({
  validateSearch: (s: Record<string, unknown>) => ({ token: String(s.token || "") }),
  component: AcceptInvitation,
});
function AcceptInvitation() {
  const { token } = Route.useSearch();
  const nav = useNavigate();
  const [displayName, setName] = useState("");
  const [password, setPassword] = useState("");
  const accept = useMutation({
    mutationFn: () => {
      const body = validate(invitationAcceptanceSchema, { token, displayName, password });
      return apiFetch("/api/v1/invitations/accept", {
        method: "POST",
        body: JSON.stringify(body),
      });
    },
    onSuccess: () => void nav({ to: "/login" }),
  });
  return (
    <AccountShell title="Davetinizi kabul edin">
      <form
        onSubmit={(e) => {
          e.preventDefault();
          accept.mutate();
        }}
        className="space-y-4"
      >
        <Field label="Ad soyad" value={displayName} set={setName} />
        <Field label="Şifre" value={password} set={setPassword} type="password" />
        {accept.error && <p className="text-sm text-red-600">{accept.error.message}</p>}
        <Submit busy={accept.isPending}>Hesabı oluştur</Submit>
      </form>
    </AccountShell>
  );
}
