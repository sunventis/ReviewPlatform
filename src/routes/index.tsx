import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/api";
import type { UserSession } from "@/lib/api-types";

export const Route = createFileRoute("/")({
  head: () => ({
    meta: [
      { title: "NPlatform — Müşteri Deneyimi Yönetimi" },
      {
        name: "description",
        content: "Yerel işletmeler için Google yorum ve WhatsApp geri bildirim yönetimi.",
      },
      { property: "og:title", content: "NPlatform — Müşteri Deneyimi Yönetimi" },
      {
        property: "og:description",
        content: "Yerel işletmeler için Google yorum ve WhatsApp geri bildirim yönetimi.",
      },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: HomePage,
});

function HomePage() {
  const session = useQuery({
    queryKey: ["session"],
    queryFn: () => apiFetch<UserSession>("/api/v1/auth/me"),
    retry: false,
  });
  const signedIn = Boolean(session.data);
  return (
    <div className="flex min-h-screen flex-col items-center justify-center bg-slate-50 px-6 py-12 text-center">
      <div className="max-w-xl">
        <div className="mb-6 flex justify-center">
          <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-slate-900 shadow-lg shadow-slate-900/20">
            <span className="font-display text-2xl font-bold text-amber-400">N</span>
          </div>
        </div>
        <h1 className="font-display text-4xl font-bold tracking-tight text-slate-800 sm:text-5xl">
          Müşteri deneyimini tek panelden yönetin
        </h1>
        <p className="mt-4 text-lg text-slate-500">
          QR değerlendirmelerini şube ve masa bazında toplayın, ekibinizle takip edin ve
          müşterilerinize doğru kanaldan dönüş yapın.
        </p>
        <div className="mt-8 flex justify-center">
          <Link
            to={signedIn ? "/dashboard" : "/login"}
            className="inline-flex items-center justify-center rounded-2xl bg-emerald-600 px-6 py-3 text-base font-semibold text-white shadow-lg shadow-emerald-600/20 transition-all hover:-translate-y-0.5 hover:bg-emerald-700 focus:outline-none focus:ring-2 focus:ring-emerald-500 focus:ring-offset-2 active:scale-[0.98]"
          >
            {signedIn ? "Panele git" : "İşletme girişi"}
          </Link>
        </div>
      </div>
    </div>
  );
}
