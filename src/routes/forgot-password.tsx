import { createFileRoute, Link } from "@tanstack/react-router";
import { useMutation } from "@tanstack/react-query";
import { useState } from "react";
import { apiFetch } from "@/lib/api";
import { accountEmailSchema, validate } from "@/lib/validation";

export const Route = createFileRoute("/forgot-password")({ component: ForgotPassword });

function ForgotPassword() {
  const [email, setEmail] = useState("");
  const [tenantSlug, setTenantSlug] = useState("");
  const request = useMutation({
    mutationFn: () => {
      const body = validate(accountEmailSchema, { email, tenantSlug });
      return apiFetch<void>("/api/v1/auth/forgot-password", {
        method: "POST",
        body: JSON.stringify(body),
      });
    },
  });
  return (
    <AccountShell title="Şifrenizi sıfırlayın">
      {request.isSuccess ? (
        <p className="rounded-xl bg-emerald-50 p-4 text-sm text-emerald-800">
          Hesap bulunursa sıfırlama bağlantısı e-posta adresinize gönderildi.
        </p>
      ) : (
        <form
          onSubmit={(e) => {
            e.preventDefault();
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
          <Submit busy={request.isPending}>Bağlantı gönder</Submit>
        </form>
      )}
      <Link to="/login" className="mt-5 block text-center text-sm font-semibold">
        Girişe dön
      </Link>
    </AccountShell>
  );
}

export function AccountShell({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <main className="grid min-h-screen place-items-center bg-slate-50 p-5">
      <section className="w-full max-w-md rounded-3xl border bg-white p-7 shadow-xl">
        <h1 className="mb-6 font-display text-2xl font-bold">{title}</h1>
        {children}
      </section>
    </main>
  );
}
export function Field({
  label,
  value,
  set,
  type = "text",
}: {
  label: string;
  value: string;
  set: (v: string) => void;
  type?: string;
}) {
  return (
    <label className="block text-sm font-semibold">
      {label}
      <input
        required
        type={type}
        maxLength={type === "password" ? 128 : 256}
        autoComplete={type === "email" ? "email" : type === "password" ? "new-password" : undefined}
        value={value}
        onChange={(e) => set(e.target.value)}
        className="mt-1.5 w-full rounded-xl border p-3 font-normal"
      />
    </label>
  );
}
export function Submit({ children, busy }: { children: React.ReactNode; busy: boolean }) {
  return (
    <button
      type="submit"
      disabled={busy}
      className="w-full rounded-xl bg-slate-950 p-3 text-sm font-bold text-white disabled:opacity-50"
    >
      {busy ? "İşleniyor…" : children}
    </button>
  );
}
