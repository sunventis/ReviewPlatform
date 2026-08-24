import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { useMutation } from "@tanstack/react-query";
import { useState } from "react";
import { ArrowLeft, Eye, EyeOff, Loader2, LockKeyhole, ShieldCheck, Store } from "lucide-react";
import { apiFetch } from "@/lib/api";
import { loginSchema, validate } from "@/lib/validation";

export const Route = createFileRoute("/login")({
  head: () => ({
    meta: [
      { title: "İşletme Girişi — NPlatform" },
      { name: "description", content: "İşletme geri bildirim panelinize güvenli giriş yapın." },
      { name: "robots", content: "noindex, nofollow" },
    ],
  }),
  component: LoginPage,
});

function LoginPage() {
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [tenantSlug, setTenantSlug] = useState("");
  const [rememberMe, setRememberMe] = useState(false);
  const [showPassword, setShowPassword] = useState(false);

  const loginMutation = useMutation({
    mutationFn: () => {
      const body = validate(loginSchema, {
        email,
        password,
        tenantSlug: tenantSlug.trim(),
        rememberMe,
      });
      return apiFetch<unknown>("/api/v1/auth/login", {
        method: "POST",
        body: JSON.stringify({ ...body, tenantSlug: body.tenantSlug || null }),
      });
    },
    onSuccess: () => void navigate({ to: "/dashboard", replace: true }),
  });

  return (
    <main className="grid min-h-screen bg-slate-950 lg:grid-cols-[1.05fr_0.95fr]">
      <section className="relative hidden overflow-hidden p-12 lg:flex lg:flex-col lg:justify-between">
        <div className="absolute inset-0 bg-[radial-gradient(circle_at_20%_20%,rgba(251,191,36,0.18),transparent_32%),radial-gradient(circle_at_80%_80%,rgba(16,185,129,0.16),transparent_30%)]" />
        <Link to="/" className="relative inline-flex w-fit items-center gap-3 text-white">
          <span className="flex size-11 items-center justify-center rounded-2xl bg-amber-400 text-slate-950">
            <Store className="size-5" />
          </span>
          <span className="font-display text-lg font-bold">NPlatform</span>
        </Link>
        <div className="relative max-w-xl">
          <p className="text-sm font-semibold uppercase tracking-[0.2em] text-amber-400">
            Müşteri deneyimi merkezi
          </p>
          <h1 className="mt-5 font-display text-5xl font-bold leading-tight text-white">
            Her geri bildirimi doğru ekibe, doğru zamanda ulaştırın.
          </h1>
          <p className="mt-5 max-w-lg text-lg leading-relaxed text-slate-300">
            Şubelerinizi tek ekrandan izleyin, sorunları masadayken yakalayın ve çözüm sürenizi
            ölçün.
          </p>
        </div>
        <div className="relative grid grid-cols-3 gap-3 text-sm text-slate-300">
          {["Şube bazlı erişim", "Güvenli QR sistemi", "Gerçek zamanlı takip"].map((item) => (
            <div
              key={item}
              className="rounded-2xl border border-white/10 bg-white/5 px-4 py-3 backdrop-blur-sm"
            >
              {item}
            </div>
          ))}
        </div>
      </section>

      <section className="flex items-center justify-center bg-slate-50 px-5 py-10 sm:px-10">
        <div className="w-full max-w-md">
          <Link
            to="/"
            className="mb-8 inline-flex items-center gap-2 text-sm font-semibold text-slate-500 transition hover:text-slate-900 lg:hidden"
          >
            <ArrowLeft className="size-4" /> Ana sayfa
          </Link>
          <div className="rounded-3xl border border-slate-200 bg-white p-7 shadow-xl shadow-slate-900/5 sm:p-9">
            <div className="flex size-12 items-center justify-center rounded-2xl bg-slate-900 text-amber-400">
              <LockKeyhole className="size-5" />
            </div>
            <h2 className="mt-5 font-display text-3xl font-bold text-slate-900">
              Panelinize giriş yapın
            </h2>
            <p className="mt-2 text-sm text-slate-500">
              İşletme hesabınız ve tenant kodunuzla devam edin.
            </p>

            <form
              onSubmit={(event) => {
                event.preventDefault();
                loginMutation.mutate();
              }}
              className="mt-7 space-y-4"
            >
              <label className="block">
                <span className="text-sm font-semibold text-slate-700">E-posta</span>
                <input
                  required
                  type="email"
                  autoComplete="email"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="siz@isletme.com"
                  className="mt-2 w-full rounded-2xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm outline-none transition focus:border-emerald-500 focus:bg-white focus:ring-2 focus:ring-emerald-500/20"
                />
              </label>
              <label className="block">
                <span className="text-sm font-semibold text-slate-700">Tenant kodu</span>
                <input
                  value={tenantSlug}
                  onChange={(e) => setTenantSlug(e.target.value.toLowerCase())}
                  placeholder="ornek-kafe"
                  className="mt-2 w-full rounded-2xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm outline-none transition focus:border-emerald-500 focus:bg-white focus:ring-2 focus:ring-emerald-500/20"
                />
                <span className="mt-1 block text-xs text-slate-400">
                  Platform yöneticisiyseniz boş bırakabilirsiniz.
                </span>
              </label>
              <label className="block">
                <span className="text-sm font-semibold text-slate-700">Parola</span>
                <span className="relative mt-2 block">
                  <input
                    required
                    type={showPassword ? "text" : "password"}
                    autoComplete="current-password"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    className="w-full rounded-2xl border border-slate-200 bg-slate-50 px-4 py-3 pr-12 text-sm outline-none transition focus:border-emerald-500 focus:bg-white focus:ring-2 focus:ring-emerald-500/20"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((value) => !value)}
                    aria-label={showPassword ? "Parolayı gizle" : "Parolayı göster"}
                    className="absolute inset-y-0 right-0 flex w-12 items-center justify-center text-slate-400 hover:text-slate-700"
                  >
                    {showPassword ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
                  </button>
                </span>
              </label>
              <div className="flex justify-between text-xs font-semibold">
                <Link to="/forgot-password" className="text-amber-700 hover:underline">
                  Şifremi unuttum
                </Link>
                <Link to="/verify-email" className="text-slate-500 hover:underline">
                  Doğrulama e-postası
                </Link>
              </div>
              <label className="flex items-center gap-2 text-sm text-slate-600">
                <input
                  type="checkbox"
                  checked={rememberMe}
                  onChange={(e) => setRememberMe(e.target.checked)}
                  className="size-4 rounded border-slate-300 text-emerald-600"
                />
                Bu cihazda oturumu açık tut
              </label>

              {loginMutation.isError && (
                <p
                  role="alert"
                  className="rounded-xl border border-rose-100 bg-rose-50 px-3 py-2.5 text-sm text-rose-700"
                >
                  {loginMutation.error instanceof Error
                    ? loginMutation.error.message
                    : "Giriş yapılamadı."}
                </p>
              )}

              <button
                disabled={loginMutation.isPending}
                type="submit"
                className="inline-flex w-full items-center justify-center gap-2 rounded-2xl bg-emerald-600 px-5 py-3.5 text-sm font-semibold text-white shadow-lg shadow-emerald-600/20 transition hover:bg-emerald-700 disabled:opacity-60"
              >
                {loginMutation.isPending ? (
                  <>
                    <Loader2 className="size-4 animate-spin" /> Giriş yapılıyor…
                  </>
                ) : (
                  "Giriş yap"
                )}
              </button>
            </form>
          </div>
          <p className="mt-5 flex items-center justify-center gap-1.5 text-xs text-slate-400">
            <ShieldCheck className="size-3.5" /> Oturumunuz güvenli HttpOnly cookie ile korunur.
          </p>
        </div>
      </section>
    </main>
  );
}
