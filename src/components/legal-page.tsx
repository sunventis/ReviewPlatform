import { Link } from "@tanstack/react-router";
import type { ReactNode } from "react";

export function LegalPage({
  title,
  updated = "22 Ağustos 2026",
  children,
}: {
  title: string;
  updated?: string;
  children: ReactNode;
}) {
  return (
    <main className="min-h-screen bg-slate-50 px-5 py-12 text-slate-800">
      <article className="mx-auto max-w-3xl rounded-3xl border bg-white p-7 shadow-sm sm:p-10">
        <Link to="/" className="text-sm font-bold text-amber-700">
          ← NPlatform
        </Link>
        <h1 className="mt-6 font-display text-3xl font-bold">{title}</h1>
        <p className="mt-2 text-xs text-slate-400">
          Son güncelleme: {updated} · Metin sürümü: 2026-08-22
        </p>
        <div className="prose prose-slate mt-8 max-w-none space-y-6 text-sm leading-7">
          {children}
        </div>
        <nav className="mt-10 flex flex-wrap gap-4 border-t pt-6 text-xs font-semibold">
          <Link to="/disclosure">Aydınlatma</Link>
          <Link to="/privacy">Gizlilik</Link>
          <Link to="/terms">Kullanım koşulları</Link>
          <Link to="/cookies">Çerezler</Link>
        </nav>
      </article>
    </main>
  );
}

export function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section>
      <h2 className="font-display text-lg font-bold">{title}</h2>
      <div className="mt-2 text-slate-600">{children}</div>
    </section>
  );
}
