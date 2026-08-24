import { createFileRoute, Link } from "@tanstack/react-router";
import { useMutation } from "@tanstack/react-query";
import { useState } from "react";
import { apiFetch } from "@/lib/api";
import { AccountShell, Field, Submit } from "./forgot-password";
import { accountEmailSchema, validate } from "@/lib/validation";

export const Route = createFileRoute("/verify-email")({ component: VerifyEmail });

function VerifyEmail() {
  const [email, setEmail] = useState("");
  const [tenantSlug, setTenantSlug] = useState("");
  const request = useMutation({
    mutationFn: () => {
      const body = validate(accountEmailSchema, { email, tenantSlug });
      return apiFetch<void>("/api/v1/auth/email-confirmation/request", {
        method: "POST",
        body: JSON.stringify(body),
      });
    },
  });
  return (
    <AccountShell title="E-posta doğrulama">
      {request.isSuccess ? (
        <p className="rounded-xl bg-emerald-50 p-4 text-sm text-emerald-800">
          Hesap uygunsa doğrulama bağlantısı gönderildi.
        </p>
      ) : (
        <form
          onSubmit={(event) => {
            event.preventDefault();
            request.mutate();
          }}
          className="space-y-4"
        >
          <Field label="E-posta" value={email} set={setEmail} type="email" />
          <Field label="İşletme kodu" value={tenantSlug} set={setTenantSlug} />
          {request.error && (
            <p role="alert" className="text-sm text-red-600">
              {request.error.message}
            </p>
          )}
          <Submit busy={request.isPending}>Doğrulama bağlantısı gönder</Submit>
        </form>
      )}
      <Link to="/login" className="mt-5 block text-center text-sm font-semibold">
        Girişe dön
      </Link>
    </AccountShell>
  );
}
