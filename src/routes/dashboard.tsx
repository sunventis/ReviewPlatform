import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useState, type ReactNode } from "react";
import QRCode from "qrcode/lib/browser.js";
import {
  BarChart3,
  Download,
  ExternalLink,
  CircleHelp,
  CheckCircle2,
  Copy,
  Loader2,
  LogOut,
  MessageSquare,
  Pencil,
  Plus,
  QrCode,
  Star,
  Store,
  TableProperties,
  Trash2,
  RotateCcw,
  Users,
} from "lucide-react";
import { ApiError, apiFetch, resetCsrfToken } from "@/lib/api";
import type {
  Business,
  CreatedQrCode,
  QrCodeRecord,
  FeedbackPage,
  FeedbackStatus,
  Location,
  Overview,
  OperationsSummary,
  OutboxPage,
  AuditLogPage,
  Touchpoint,
  UserSession,
  TenantUser,
  PlatformTenant,
  OwnerOnboarding,
  TenantUsage,
  SupportDiagnostics,
} from "@/lib/api-types";
import {
  businessSchema,
  invitationSchema,
  locationSchema,
  membershipSchema,
  qrCreateSchema,
  tenantCreateSchema,
  touchpointSchema,
  validate,
} from "@/lib/validation";

export const Route = createFileRoute("/dashboard")({
  head: () => ({
    meta: [
      { title: "İşletme Paneli — NPlatform" },
      { name: "robots", content: "noindex, nofollow" },
    ],
  }),
  component: Dashboard,
});

type Tab = "overview" | "feedback" | "setup" | "users" | "operations" | "platform";
const labels: Record<FeedbackStatus, string> = {
  New: "Yeni",
  InReview: "İnceleniyor",
  Resolved: "Çözüldü",
  Archived: "Arşiv",
};

function Dashboard() {
  const navigate = useNavigate();
  const cache = useQueryClient();
  const [tab, setTab] = useState<Tab>("overview");
  const session = useQuery({
    queryKey: ["session"],
    queryFn: () => apiFetch<UserSession>("/api/v1/auth/me"),
    retry: false,
  });
  if (session.error instanceof ApiError && session.error.status === 401)
    void navigate({ to: "/login", replace: true });
  if (session.isPending) return <Loading full />;
  if (!session.data)
    return <main className="grid min-h-screen place-items-center">Oturum doğrulanamadı.</main>;
  const isPlatformAdmin = session.data.roles.includes("PlatformAdmin");
  const activeTab: Tab =
    isPlatformAdmin && tab !== "platform" && tab !== "operations" ? "operations" : tab;
  const logout = async () => {
    await apiFetch<void>("/api/v1/auth/logout", { method: "POST" });
    resetCsrfToken();
    cache.clear();
    await navigate({ to: "/login", replace: true });
  };
  return (
    <div className="min-h-screen bg-slate-50">
      <header className="border-b bg-white">
        <div className="mx-auto flex max-w-7xl items-center justify-between px-5 py-4">
          <div className="flex items-center gap-3">
            <span className="grid size-10 place-items-center rounded-xl bg-slate-950 text-amber-400">
              <Store />
            </span>
            <div>
              <b>NPlatform</b>
              <p className="text-xs text-slate-500">{session.data.displayName}</p>
            </div>
          </div>
          <button
            onClick={() => void logout()}
            className="flex gap-2 rounded-lg border px-3 py-2 text-sm"
          >
            <LogOut className="size-4" />
            Çıkış
          </button>
        </div>
      </header>
      <div className="mx-auto grid max-w-7xl gap-6 px-5 py-6 lg:grid-cols-[220px_1fr]">
        <nav className="flex gap-2 overflow-auto lg:flex-col">
          {(isPlatformAdmin
            ? [
                ["operations", "Operasyon merkezi", BarChart3] as const,
                ["platform", "Tenant yönetimi", Store] as const,
              ]
            : ([
                ["overview", "Genel bakış", BarChart3],
                ["feedback", "Geri bildirimler", MessageSquare],
                ["setup", "İşletme ve QR", QrCode],
                ["users", "Kullanıcılar", Users],
              ] as const)
          ).map(([id, text, Icon]) => (
            <button
              key={id}
              onClick={() => setTab(id)}
              className={`flex shrink-0 items-center gap-2 rounded-xl px-4 py-3 text-sm font-bold ${activeTab === id ? "bg-slate-950 text-white" : "bg-white text-slate-600"}`}
            >
              <Icon className="size-4" />
              {text}
            </button>
          ))}
        </nav>
        <main>
          {isPlatformAdmin && activeTab === "platform" ? (
            <PlatformPanel />
          ) : isPlatformAdmin ? (
            <OperationsPanel />
          ) : tab === "overview" ? (
            <OverviewPanel setTab={setTab} />
          ) : tab === "feedback" ? (
            <FeedbackPanel />
          ) : tab === "users" ? (
            <UsersPanel />
          ) : (
            <SetupPanel />
          )}
        </main>
      </div>
    </div>
  );
}

function PlatformPanel() {
  const cache = useQueryClient();
  const [selected, setSelected] = useState<string | null>(null);
  const [createdOnboarding, setCreatedOnboarding] = useState<OwnerOnboarding | null>(null);
  const [form, setForm] = useState({
    name: "",
    slug: "",
    ownerEmail: "",
    ownerDisplayName: "",
  });
  const tenants = useQuery({
    queryKey: ["platform-tenants"],
    queryFn: () => apiFetch<PlatformTenant[]>("/api/v1/platform/tenants"),
  });
  const create = useMutation({
    mutationFn: () => {
      const body = validate(tenantCreateSchema, form);
      return apiFetch<OwnerOnboarding>("/api/v1/platform/tenants", {
        method: "POST",
        body: JSON.stringify(body),
      });
    },
    onSuccess: async (result) => {
      setCreatedOnboarding(result);
      setForm({ name: "", slug: "", ownerEmail: "", ownerDisplayName: "" });
      await cache.invalidateQueries({ queryKey: ["platform-tenants"] });
    },
  });
  return (
    <>
      <Title
        title="Tenant yönetimi"
        subtitle="Müşteri hesapları, abonelikler, kotalar ve güvenli destek teşhisi."
      />
      <section className="rounded-2xl border bg-white p-5">
        <h2 className="font-bold">Yeni tenant ve sahip hesabı</h2>
        <div className="mt-4 grid gap-3 md:grid-cols-2">
          <Input label="İşletme adı" value={form.name} set={(name) => setForm({ ...form, name })} />
          <Input
            label="Tenant kodu"
            value={form.slug}
            set={(slug) =>
              setForm({ ...form, slug: slug.toLowerCase().replace(/[^a-z0-9-]/g, "") })
            }
          />
          <Input
            label="Sahip e-postası"
            type="email"
            value={form.ownerEmail}
            set={(ownerEmail) => setForm({ ...form, ownerEmail })}
          />
          <Input
            label="Sahip adı"
            value={form.ownerDisplayName}
            set={(ownerDisplayName) => setForm({ ...form, ownerDisplayName })}
          />
        </div>
        {create.error && <ErrorBox error={create.error} />}
        {createdOnboarding?.onboardingUrl && <OnboardingLink result={createdOnboarding} />}
        <button
          disabled={Object.values(form).some((x) => !x) || create.isPending}
          onClick={() => create.mutate()}
          className="mt-4 rounded-xl bg-slate-950 px-4 py-2.5 text-sm font-bold text-white disabled:opacity-40"
        >
          Tenant oluştur
        </button>
      </section>
      <div className="mt-6 grid gap-4 xl:grid-cols-[1fr_1.2fr]">
        <section className="space-y-3">
          {tenants.isPending ? (
            <Loading />
          ) : tenants.isError ? (
            <ErrorBox error={tenants.error} />
          ) : (
            tenants.data.map((tenant) => (
              <button
                key={tenant.id}
                onClick={() => setSelected(tenant.id)}
                className={`w-full rounded-2xl border bg-white p-4 text-left ${selected === tenant.id ? "border-amber-400" : ""}`}
              >
                <div className="flex justify-between">
                  <b>{tenant.name}</b>
                  <span className={tenant.isActive ? "text-emerald-700" : "text-red-700"}>
                    {tenant.isActive ? "Aktif" : "Askıda"}
                  </span>
                </div>
                <p className="mt-1 text-xs text-slate-500">
                  {tenant.slug} · {tenant.plan} · {tenant.status}
                </p>
              </button>
            ))
          )}
        </section>
        {selected ? (
          <TenantControl
            key={selected}
            tenant={tenants.data?.find((x) => x.id === selected)}
            onRefresh={() => cache.invalidateQueries({ queryKey: ["platform-tenants"] })}
          />
        ) : (
          <Empty />
        )}
      </div>
    </>
  );
}

function TenantControl({
  tenant,
  onRefresh,
}: {
  tenant: PlatformTenant | undefined;
  onRefresh: () => Promise<unknown>;
}) {
  const cache = useQueryClient();
  const id = tenant?.id;
  const usage = useQuery({
    queryKey: ["tenant-usage", id],
    queryFn: () => apiFetch<TenantUsage>(`/api/v1/platform/tenants/${id}/usage`),
    enabled: !!id,
  });
  const diagnostics = useQuery({
    queryKey: ["tenant-diagnostics", id],
    queryFn: () =>
      apiFetch<SupportDiagnostics>(`/api/v1/platform/tenants/${id}/support-diagnostics`),
    enabled: !!id,
  });
  const presets = {
    Starter: [5, 3, 50, 1000],
    Growth: [20, 10, 250, 10000],
    Scale: [100, 50, 2000, 100000],
  } as const;
  const [plan, setPlan] = useState<keyof typeof presets>(tenant?.plan || "Starter");
  const [status, setStatus] = useState(tenant?.status || "Trialing");
  const onboarding = useMutation({
    mutationFn: () =>
      apiFetch<OwnerOnboarding>(`/api/v1/platform/tenants/${id}/owner-onboarding`, {
        method: "POST",
      }),
  });
  const active = useMutation({
    mutationFn: () =>
      apiFetch<void>(`/api/v1/platform/tenants/${id}/active`, {
        method: "PATCH",
        body: JSON.stringify({ isActive: !tenant?.isActive }),
      }),
    onSuccess: onRefresh,
  });
  const subscription = useMutation({
    mutationFn: () => {
      const [maxUsers, maxLocations, maxTouchpoints, monthlyFeedbackLimit] = presets[plan];
      const start = new Date();
      const end = new Date(start);
      end.setMonth(end.getMonth() + 1);
      return apiFetch<void>(`/api/v1/platform/tenants/${id}/subscription`, {
        method: "PUT",
        body: JSON.stringify({
          plan,
          status,
          maxUsers,
          maxLocations,
          maxTouchpoints,
          monthlyFeedbackLimit,
          periodStartUtc: start.toISOString(),
          periodEndUtc: end.toISOString(),
        }),
      });
    },
    onSuccess: async () => {
      await onRefresh();
      await cache.invalidateQueries({ queryKey: ["tenant-usage", id] });
    },
  });
  if (!tenant) return <Loading />;
  return (
    <section className="rounded-2xl border bg-white p-5">
      <div className="flex justify-between">
        <div>
          <h2 className="font-bold">{tenant.name}</h2>
          <p className="text-xs text-slate-500">Destek işlemleri impersonation yapmaz.</p>
        </div>
        <button
          onClick={() => active.mutate()}
          className="h-fit rounded-lg border px-3 py-2 text-xs font-bold"
        >
          {tenant.isActive ? "Askıya al" : "Aktifleştir"}
        </button>
      </div>
      <div className="mt-5 grid gap-3 sm:grid-cols-2">
        <Select
          label="Paket"
          value={plan}
          set={(v) => setPlan(v as keyof typeof presets)}
          options={[
            ["Starter", "Starter"],
            ["Growth", "Growth"],
            ["Scale", "Scale"],
          ]}
        />
        <Select
          label="Abonelik durumu"
          value={status}
          set={(v) => setStatus(v as PlatformTenant["status"])}
          options={[
            ["Trialing", "Deneme"],
            ["Active", "Aktif"],
            ["PastDue", "Ödeme gecikmiş"],
            ["Canceled", "İptal"],
          ]}
        />
      </div>
      <button
        onClick={() => subscription.mutate()}
        className="mt-3 rounded-lg bg-slate-950 px-3 py-2 text-xs font-bold text-white"
      >
        Paketi uygula
      </button>
      <div className="mt-5 border-t pt-5">
        <h3 className="text-sm font-bold">İşletme sahibinin ilk girişi</h3>
        <p className="mt-1 text-xs text-slate-500">
          Sahibin kendi parolasını belirlemesi için tek kullanımlık bağlantı üretir.
        </p>
        <button
          disabled={onboarding.isPending}
          onClick={() => onboarding.mutate()}
          className="mt-3 rounded-lg border px-3 py-2 text-xs font-bold disabled:opacity-40"
        >
          {onboarding.isPending ? "Üretiliyor..." : "Şifre bağlantısı oluştur"}
        </button>
        {onboarding.error && <ErrorBox error={onboarding.error} />}
        {onboarding.data?.onboardingUrl && <OnboardingLink result={onboarding.data} />}
        {onboarding.isSuccess && !onboarding.data.onboardingUrl && (
          <div className="mt-4 rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-900">
            <b>Şifre belirleme bağlantısı hazırlandı</b>
            <p className="mt-1 text-xs">
              Bağlantı {onboarding.data.recipient} adresine gönderilmek üzere bildirim kuyruğuna
              alındı.
            </p>
          </div>
        )}
      </div>
      {usage.data && (
        <div className="mt-5 grid gap-2 sm:grid-cols-2">
          <Usage label="Kullanıcı" data={usage.data.users} />
          <Usage label="Şube" data={usage.data.locations} />
          <Usage label="Masa" data={usage.data.touchpoints} />
          <Usage label="Aylık feedback" data={usage.data.monthlyFeedback} />
        </div>
      )}
      {diagnostics.data && (
        <div className="mt-5 rounded-xl bg-slate-50 p-4 text-sm">
          <b>Destek teşhisi</b>
          <p>
            Kuyruk: {diagnostics.data.pendingOutbox} · Dead-letter:{" "}
            {diagnostics.data.deadLetterOutbox}
          </p>
          <p>
            Son feedback:{" "}
            {diagnostics.data.lastFeedbackUtc
              ? new Date(diagnostics.data.lastFeedbackUtc).toLocaleString("tr-TR")
              : "Yok"}
          </p>
        </div>
      )}
    </section>
  );
}

function OnboardingLink({ result }: { result: OwnerOnboarding }) {
  if (!result.onboardingUrl) return null;
  return (
    <div className="mt-4 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm">
      <b>Şifre belirleme bağlantısı hazır</b>
      <p className="mt-1 text-xs text-slate-600">Alıcı: {result.recipient}</p>
      <a
        href={result.onboardingUrl}
        target="_blank"
        rel="noreferrer"
        className="mt-3 inline-flex rounded-lg bg-slate-950 px-3 py-2 text-xs font-bold text-white"
      >
        Şifre belirleme sayfasını aç
      </a>
    </div>
  );
}

function Usage({ label, data }: { label: string; data: { used: number; limit: number } }) {
  const ratio = Math.min(100, Math.round((data.used / data.limit) * 100));
  return (
    <div className="rounded-xl border p-3 text-sm">
      <div className="flex justify-between">
        <b>{label}</b>
        <span>
          {data.used}/{data.limit}
        </span>
      </div>
      <div className="mt-2 h-2 rounded bg-slate-100">
        <div
          className={`h-2 rounded ${ratio >= 90 ? "bg-red-500" : "bg-emerald-500"}`}
          style={{ width: `${ratio}%` }}
        />
      </div>
    </div>
  );
}

function OperationsPanel() {
  const cache = useQueryClient();
  const summary = useQuery({
    queryKey: ["operations", "summary"],
    queryFn: () => apiFetch<OperationsSummary>("/api/v1/operations/summary"),
    refetchInterval: 30_000,
  });
  const outbox = useQuery({
    queryKey: ["operations", "outbox"],
    queryFn: () => apiFetch<OutboxPage>("/api/v1/operations/outbox?pageSize=25"),
    refetchInterval: 30_000,
  });
  const audit = useQuery({
    queryKey: ["operations", "audit"],
    queryFn: () => apiFetch<AuditLogPage>("/api/v1/operations/audit-logs?pageSize=25"),
    refetchInterval: 30_000,
  });
  const retry = useMutation({
    mutationFn: (id: string) =>
      apiFetch<void>(`/api/v1/operations/outbox/${id}/retry`, { method: "POST" }),
    onSuccess: async () => cache.invalidateQueries({ queryKey: ["operations"] }),
  });
  if (summary.isPending) return <Loading />;
  if (summary.isError) return <ErrorBox error={summary.error} />;
  return (
    <>
      <Title title="Operasyon merkezi" subtitle="Kuyruk, alarm, yedek ve audit durumunu izleyin." />
      <div className="grid gap-4 sm:grid-cols-3">
        <Metric label="Bekleyen işler" value={summary.data.outbox.pending} />
        <Metric label="Dead-letter" value={summary.data.outbox.deadLetters} />
        <Metric
          label="Son yedek"
          value={
            summary.data.backup.latestBackup
              ? new Date(summary.data.backup.latestBackup).toLocaleString("tr-TR")
              : summary.data.backup.enabled
                ? "Henüz yok"
                : "Kapalı"
          }
        />
      </div>
      {summary.data.alerts.map((alert) => (
        <div
          key={alert.code}
          className={`mt-4 rounded-xl border p-4 text-sm ${alert.severity === "critical" ? "border-red-200 bg-red-50 text-red-800" : "border-amber-200 bg-amber-50 text-amber-900"}`}
        >
          <b>{alert.severity === "critical" ? "Kritik" : "Uyarı"}:</b> {alert.message}
        </div>
      ))}
      <section className="mt-6 rounded-2xl border bg-white p-5">
        <h2 className="font-bold">Bildirim kuyruğu</h2>
        {outbox.isError ? (
          <ErrorBox error={outbox.error} />
        ) : (
          <div className="mt-4 space-y-2">
            {outbox.data?.items.map((item) => (
              <div
                key={item.id}
                className="flex flex-wrap items-center justify-between gap-3 rounded-xl bg-slate-50 p-3 text-sm"
              >
                <span>
                  <b>{item.type}</b> ·{" "}
                  {item.deadLetteredAtUtc
                    ? "Teslim edilemedi"
                    : item.processedAtUtc
                      ? "Tamamlandı"
                      : "Bekliyor"}{" "}
                  · {item.attemptCount} deneme
                </span>
                {item.deadLetteredAtUtc && (
                  <button
                    onClick={() => retry.mutate(item.id)}
                    className="font-bold text-amber-700"
                  >
                    Tekrar dene
                  </button>
                )}
              </div>
            ))}
          </div>
        )}
      </section>
      <section className="mt-6 rounded-2xl border bg-white p-5">
        <h2 className="font-bold">Son audit hareketleri</h2>
        {audit.isError ? (
          <ErrorBox error={audit.error} />
        ) : (
          <div className="mt-4 space-y-2">
            {audit.data?.items.map((item) => (
              <div key={item.id} className="rounded-xl bg-slate-50 p-3 text-sm">
                <b>{getAuditDescription(item.action, item.entityType)}</b>
                <p className="mt-1 text-xs font-medium text-slate-600">
                  {item.businessNames.length > 0 ? item.businessNames.join(", ") : item.tenantName}
                </p>
                <p className="mt-0.5 text-xs text-slate-500">
                  {new Date(item.createdAtUtc).toLocaleString("tr-TR")} ·{" "}
                  {item.actorName || (item.ipAddress ? "Müşteri işlemi" : "Sistem işlemi")}
                </p>
              </div>
            ))}
          </div>
        )}
      </section>
    </>
  );
}

const auditActionLabels: Record<string, string> = {
  Added: "oluşturuldu",
  Modified: "güncellendi",
  Deleted: "silindi",
  SupportDiagnosticsViewed: "destek tanıları görüntülendi",
  SubscriptionChanged: "abonelik bilgileri güncellendi",
  TenantSuspended: "işletme hesabı askıya alındı",
  TenantActivated: "işletme hesabı yeniden etkinleştirildi",
  DataExported: "işletme verileri dışa aktarıldı",
};

const auditEntityLabels: Record<string, string> = {
  CustomerFeedback: "Müşteri geri bildirimi",
  SurveySession: "Anket oturumu",
  Business: "İşletme",
  Location: "Şube",
  Touchpoint: "Masa",
  QrCode: "QR kod",
  TenantMembership: "Kullanıcı yetkisi",
  UserInvitation: "Kullanıcı daveti",
  TenantSubscription: "Abonelik",
  PlatformTenant: "İşletme hesabı",
};

function getAuditDescription(action: string, entityType: string) {
  const entity = auditEntityLabels[entityType] ?? "Kayıt";
  const translatedAction = auditActionLabels[action];
  if (translatedAction) return `${entity} ${translatedAction}`;
  return `${entity} üzerinde işlem yapıldı`;
}

function Metric({ label, value }: { label: string; value: string | number }) {
  return (
    <div className="rounded-2xl border bg-white p-5">
      <p className="text-sm text-slate-500">{label}</p>
      <p className="mt-2 text-2xl font-bold">{value}</p>
    </div>
  );
}

function OverviewPanel({ setTab }: { setTab: (v: Tab) => void }) {
  const q = useQuery({
    queryKey: ["overview"],
    queryFn: () => apiFetch<Overview>("/api/v1/feedback/overview"),
  });
  if (q.isPending) return <Loading />;
  if (q.isError) return <ErrorBox error={q.error} />;
  const cards = [
    ["Toplam değerlendirme", q.data.total],
    ["Ortalama puan", q.data.averageRating.toFixed(1)],
    ["Açık kayıt", q.data.open],
    ["Google tıklaması", q.data.googleReviewLinkClicks],
  ];
  return (
    <>
      <Title title="Genel bakış" subtitle="Canlı müşteri deneyimi metrikleri." />
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {cards.map(([x, y]) => (
          <div key={x} className="rounded-2xl border bg-white p-5 shadow-sm">
            <p className="text-sm text-slate-500">{x}</p>
            <p className="mt-3 text-3xl font-bold">{y}</p>
          </div>
        ))}
      </div>
      <div className="mt-5 rounded-2xl border bg-white p-6">
        <b>{q.data.open} kayıt aksiyon bekliyor</b>
        <p className="mt-2 text-sm text-slate-500">Çözülen kayıt: {q.data.resolved}</p>
        <button
          onClick={() => setTab("feedback")}
          className="mt-4 rounded-xl bg-slate-950 px-4 py-2 text-sm font-bold text-white"
        >
          Kayıtları incele
        </button>
      </div>
    </>
  );
}

function FeedbackPanel() {
  const cache = useQueryClient();
  const canAnonymize = cache
    .getQueryData<UserSession>(["session"])
    ?.roles.some((role) => role === "TenantOwner" || role === "Manager");
  const [status, setStatus] = useState("");
  const [rating, setRating] = useState("");
  const params = new URLSearchParams({
    pageSize: "50",
    ...(status && { status }),
    ...(rating && { rating }),
  });
  const q = useQuery({
    queryKey: ["feedback", status, rating],
    queryFn: () => apiFetch<FeedbackPage>(`/api/v1/feedback?${params}`),
  });
  const update = useMutation({
    mutationFn: ({ id, status }: { id: string; status: FeedbackStatus }) =>
      apiFetch<void>(`/api/v1/feedback/${id}/status`, {
        method: "PATCH",
        body: JSON.stringify({ status, assignedToUserId: null }),
      }),
    onSuccess: async () => {
      await Promise.all([
        cache.invalidateQueries({ queryKey: ["feedback"] }),
        cache.invalidateQueries({ queryKey: ["overview"] }),
      ]);
    },
  });
  const anonymize = useMutation({
    mutationFn: (id: string) =>
      apiFetch<void>(`/api/v1/privacy/feedback/${id}/anonymize`, { method: "POST" }),
    onSuccess: async () => cache.invalidateQueries({ queryKey: ["feedback"] }),
  });
  return (
    <>
      <Title
        title="Geri bildirimler"
        subtitle="Kayıtları filtreleyin ve operasyonel durumlarını yönetin."
      />
      <div className="mb-4 flex gap-3">
        <select
          value={status}
          onChange={(e) => setStatus(e.target.value)}
          className="rounded-xl border bg-white p-2.5 text-sm"
        >
          <option value="">Tüm durumlar</option>
          {Object.entries(labels).map(([v, l]) => (
            <option key={v} value={v}>
              {l}
            </option>
          ))}
        </select>
        <select
          value={rating}
          onChange={(e) => setRating(e.target.value)}
          className="rounded-xl border bg-white p-2.5 text-sm"
        >
          <option value="">Tüm puanlar</option>
          {[1, 2, 3, 4, 5].map((x) => (
            <option key={x}>{x}</option>
          ))}
        </select>
      </div>
      {q.isPending ? (
        <Loading />
      ) : q.isError ? (
        <ErrorBox error={q.error} />
      ) : (
        <div className="space-y-3">
          {q.data.items.length === 0 && <Empty />}
          {q.data.items.map((x) => (
            <article key={x.id} className="rounded-2xl border bg-white p-5 shadow-sm">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <span className="font-bold text-amber-500">
                  {"★".repeat(x.rating)}
                  <i className="not-italic text-slate-200">{"★".repeat(5 - x.rating)}</i>
                </span>
                <select
                  aria-label="Durum"
                  value={x.status}
                  disabled={update.isPending}
                  onChange={(e) =>
                    update.mutate({ id: x.id, status: e.target.value as FeedbackStatus })
                  }
                  className="rounded-lg border bg-white px-2 py-1 text-xs font-bold"
                >
                  {Object.entries(labels).map(([v, l]) => (
                    <option key={v} value={v}>
                      {l}
                    </option>
                  ))}
                </select>
              </div>
              <p className="mt-3 text-sm text-slate-700">
                {x.message || "Yazılı yorum bırakılmadı."}
              </p>
              <p className="mt-3 text-xs text-slate-400">
                {x.locationName} · {x.touchpointName} ·{" "}
                {new Date(x.createdAtUtc).toLocaleString("tr-TR")}
              </p>
              {canAnonymize && (x.message || x.status !== "Archived") && (
                <button
                  onClick={() => anonymize.mutate(x.id)}
                  className="mt-3 rounded-lg border px-3 py-2 text-xs font-bold text-red-700"
                >
                  Kişisel verileri anonimleştir
                </button>
              )}
            </article>
          ))}
        </div>
      )}
    </>
  );
}

function UsersPanel() {
  const cache = useQueryClient();
  const [email, setEmail] = useState("");
  const [role, setRole] = useState("Staff");
  const [allLocations, setAllLocations] = useState(true);
  const [locationIds, setLocationIds] = useState<string[]>([]);
  const users = useQuery({
    queryKey: ["users"],
    queryFn: () => apiFetch<TenantUser[]>("/api/v1/users"),
  });
  const locations = useQuery({
    queryKey: ["locations"],
    queryFn: () => apiFetch<Location[]>("/api/v1/locations"),
  });
  const refresh = async () => cache.invalidateQueries({ queryKey: ["users"] });
  const invite = useMutation({
    mutationFn: () => {
      const body = validate(invitationSchema, {
        email,
        role,
        allLocations,
        locationIds: allLocations ? [] : locationIds,
      });
      return apiFetch("/api/v1/users/invitations", {
        method: "POST",
        body: JSON.stringify(body),
      });
    },
    onSuccess: async () => {
      setEmail("");
      await refresh();
    },
  });
  const setActive = useMutation({
    mutationFn: ({ id, isActive }: { id: string; isActive: boolean }) =>
      apiFetch<void>(`/api/v1/users/${id}/active`, {
        method: "PATCH",
        body: JSON.stringify({ isActive }),
      }),
    onSuccess: refresh,
  });
  const revoke = useMutation({
    mutationFn: (id: string) =>
      apiFetch<void>(`/api/v1/users/${id}/revoke-sessions`, { method: "POST" }),
  });
  const toggleLocation = (id: string) =>
    setLocationIds((x) => (x.includes(id) ? x.filter((v) => v !== id) : [...x, id]));
  const exportData = async () => {
    const data = await apiFetch<object>("/api/v1/privacy/tenant-export", { method: "POST" });
    const link = document.createElement("a");
    link.href = URL.createObjectURL(
      new Blob([JSON.stringify(data, null, 2)], { type: "application/json" }),
    );
    link.download = `nplatform-export-${new Date().toISOString().slice(0, 10)}.json`;
    link.click();
    URL.revokeObjectURL(link.href);
  };
  return (
    <>
      <Title
        title="Kullanıcı ve yetki yönetimi"
        subtitle="Ekibinizi davet edin, rollerini ve şube erişimlerini yönetin."
      />
      <button
        onClick={() => void exportData()}
        className="mb-4 rounded-xl border bg-white px-4 py-2 text-sm font-bold"
      >
        İşletme verilerini dışa aktar
      </button>
      <section className="rounded-2xl border bg-white p-5">
        <h2 className="font-bold">Yeni kullanıcı davet et</h2>
        <div className="mt-4 grid gap-3 md:grid-cols-2">
          <Input label="E-posta" value={email} set={setEmail} type="email" />
          <Select
            label="Rol"
            value={role}
            set={setRole}
            options={[
              ["Manager", "Yönetici"],
              ["Staff", "Personel"],
              ["Analyst", "Analist"],
            ]}
          />
        </div>
        <label className="mt-4 flex gap-2 text-sm font-semibold">
          <input
            type="checkbox"
            checked={allLocations}
            onChange={(e) => setAllLocations(e.target.checked)}
          />
          Tüm şubelere erişebilir
        </label>
        {!allLocations && (
          <div className="mt-3 flex flex-wrap gap-2">
            {locations.data?.map((x) => (
              <label key={x.id} className="rounded-lg border px-3 py-2 text-sm">
                <input
                  className="mr-2"
                  type="checkbox"
                  checked={locationIds.includes(x.id)}
                  onChange={() => toggleLocation(x.id)}
                />
                {x.name}
              </label>
            ))}
          </div>
        )}
        {invite.error && <ErrorBox error={invite.error} />}
        <button
          disabled={!email || (!allLocations && locationIds.length === 0) || invite.isPending}
          onClick={() => invite.mutate()}
          className="mt-4 rounded-xl bg-slate-950 px-4 py-2.5 text-sm font-bold text-white disabled:opacity-40"
        >
          Davet gönder
        </button>
      </section>
      <section className="mt-5 space-y-3">
        {users.isPending ? (
          <Loading />
        ) : users.isError ? (
          <ErrorBox error={users.error} />
        ) : (
          users.data.map((user) => (
            <UserEditor
              key={user.id}
              user={user}
              locations={locations.data || []}
              onRefresh={refresh}
              onActive={(isActive) => setActive.mutate({ id: user.id, isActive })}
              onRevoke={() => revoke.mutate(user.id)}
            />
          ))
        )}
      </section>
    </>
  );
}

function UserEditor({
  user,
  locations,
  onRefresh,
  onActive,
  onRevoke,
}: {
  user: TenantUser;
  locations: Location[];
  onRefresh: () => Promise<unknown>;
  onActive: (active: boolean) => void;
  onRevoke: () => void;
}) {
  const [role, setRole] = useState(user.role);
  const [all, setAll] = useState(user.allLocations);
  const [ids, setIds] = useState(user.locationIds);
  const save = useMutation({
    mutationFn: () => {
      const body = validate(membershipSchema, {
        role,
        allLocations: all,
        locationIds: all ? [] : ids,
      });
      return apiFetch<void>(`/api/v1/users/${user.id}`, {
        method: "PATCH",
        body: JSON.stringify(body),
      });
    },
    onSuccess: onRefresh,
  });
  const toggle = (id: string) =>
    setIds((x) => (x.includes(id) ? x.filter((v) => v !== id) : [...x, id]));
  return (
    <article className="rounded-2xl border bg-white p-5">
      <div className="flex justify-between gap-3">
        <div>
          <b>{user.displayName}</b>
          <p className="text-sm text-slate-500">{user.email}</p>
        </div>
        <span
          className={`h-fit rounded-full px-3 py-1 text-xs font-bold ${user.isActive ? "bg-emerald-50 text-emerald-700" : "bg-red-50 text-red-700"}`}
        >
          {user.isActive ? "Aktif" : "Pasif"}
        </span>
      </div>
      {user.role !== "TenantOwner" && (
        <>
          <div className="mt-4 grid gap-3 md:grid-cols-2">
            <Select
              label="Rol"
              value={role}
              set={setRole}
              options={[
                ["Manager", "Yönetici"],
                ["Staff", "Personel"],
                ["Analyst", "Analist"],
              ]}
            />
            <label className="flex items-center gap-2 text-sm font-semibold">
              <input type="checkbox" checked={all} onChange={(e) => setAll(e.target.checked)} />
              Tüm şubeler
            </label>
          </div>
          {!all && (
            <div className="mt-3 flex flex-wrap gap-2">
              {locations.map((x) => (
                <label key={x.id} className="rounded-lg border px-3 py-2 text-sm">
                  <input
                    className="mr-2"
                    type="checkbox"
                    checked={ids.includes(x.id)}
                    onChange={() => toggle(x.id)}
                  />
                  {x.name}
                </label>
              ))}
            </div>
          )}
          {save.error && <ErrorBox error={save.error} />}
          <div className="mt-4 flex flex-wrap gap-2">
            <button
              disabled={!all && ids.length === 0}
              onClick={() => save.mutate()}
              className="rounded-lg bg-slate-950 px-3 py-2 text-xs font-bold text-white"
            >
              Yetkiyi kaydet
            </button>
            <button
              onClick={() => onActive(!user.isActive)}
              className="rounded-lg border px-3 py-2 text-xs font-bold"
            >
              {user.isActive ? "Hesabı pasifleştir" : "Hesabı aktifleştir"}
            </button>
            <button onClick={onRevoke} className="rounded-lg border px-3 py-2 text-xs font-bold">
              Aktif oturumları kapat
            </button>
          </div>
        </>
      )}
    </article>
  );
}

function SetupPanel() {
  const cache = useQueryClient();
  const [businessId, setBusinessId] = useState("");
  const [locationId, setLocationId] = useState("");
  const [touchpointId, setTouchpointId] = useState("");
  const [editingBusinessId, setEditingBusinessId] = useState<string | null>(null);
  const [editingLocationId, setEditingLocationId] = useState<string | null>(null);
  const [editingTouchpointId, setEditingTouchpointId] = useState<string | null>(null);
  const [qr, setQr] = useState<CreatedQrCode | null>(null);
  const [savedQrLinks, setSavedQrLinks] = useState<Record<string, string>>({});
  const [completedStep, setCompletedStep] = useState<string | null>(null);
  const [f, setF] = useState({
    business: "",
    slug: "",
    location: "",
    placeId: "",
    whatsapp: "",
    table: "",
    code: "",
  });
  const businesses = useQuery({
    queryKey: ["businesses"],
    queryFn: () => apiFetch<Business[]>("/api/v1/businesses"),
  });
  const locations = useQuery({
    queryKey: ["locations"],
    queryFn: () => apiFetch<Location[]>("/api/v1/locations"),
  });
  const touchpoints = useQuery({
    queryKey: ["touchpoints"],
    queryFn: () => apiFetch<Touchpoint[]>("/api/v1/touchpoints"),
  });
  const qrCodes = useQuery({
    queryKey: ["qr-codes"],
    queryFn: () => apiFetch<QrCodeRecord[]>("/api/v1/qr-codes"),
  });
  useEffect(() => {
    try {
      setSavedQrLinks(JSON.parse(localStorage.getItem("review-platform:qr-links") || "{}"));
    } catch {
      setSavedQrLinks({});
    }
  }, []);
  const mutate = useMutation({
    onMutate: () => setCompletedStep(null),
    mutationFn: async (kind: string) => {
      if (kind === "business") {
        const body = validate(businessSchema, { name: f.business, slug: f.slug });
        return apiFetch("/api/v1/businesses", {
          method: "POST",
          body: JSON.stringify(body),
        });
      }
      if (kind === "business-update") {
        const body = validate(businessSchema, { name: f.business, slug: f.slug });
        return apiFetch<Business>(`/api/v1/businesses/${editingBusinessId}`, {
          method: "PUT",
          body: JSON.stringify(body),
        });
      }
      if (kind === "location") {
        const body = validate(locationSchema, {
          businessId,
          name: f.location,
          googlePlaceId: f.placeId.trim() || null,
          whatsappNumber: f.whatsapp.trim() || null,
        });
        return apiFetch("/api/v1/locations", {
          method: "POST",
          body: JSON.stringify(body),
        });
      }
      if (kind === "location-update") {
        const body = validate(locationSchema.omit({ businessId: true }), {
          name: f.location,
          googlePlaceId: f.placeId.trim() || null,
          whatsappNumber: f.whatsapp.trim() || null,
        });
        return apiFetch<Location>(`/api/v1/locations/${editingLocationId}`, {
          method: "PUT",
          body: JSON.stringify(body),
        });
      }
      if (kind === "table") {
        const body = validate(touchpointSchema, {
          locationId,
          name: f.table,
          code: f.code,
          type: "Table",
        });
        return apiFetch("/api/v1/touchpoints", {
          method: "POST",
          body: JSON.stringify(body),
        });
      }
      if (kind === "table-update") {
        const body = validate(touchpointSchema.omit({ locationId: true }), {
          name: f.table,
          code: f.code,
          type: "Table",
        });
        return apiFetch<Touchpoint>(`/api/v1/touchpoints/${editingTouchpointId}`, {
          method: "PUT",
          body: JSON.stringify(body),
        });
      }
      const body = validate(qrCreateSchema, { touchpointId, expiresAtUtc: null });
      return apiFetch<CreatedQrCode>("/api/v1/qr-codes", {
        method: "POST",
        body: JSON.stringify(body),
      });
    },
    onSuccess: async (data, kind) => {
      setCompletedStep(kind);
      if (kind === "business" || kind === "business-update") {
        const business = data as Business;
        setBusinessId(business.id);
        if (kind === "business") {
          setLocationId("");
          setTouchpointId("");
        }
        setEditingBusinessId(null);
        setF((current) => ({ ...current, business: "", slug: "" }));
      } else if (kind === "location" || kind === "location-update") {
        const location = data as Location;
        setLocationId(location.id);
        if (kind === "location") setTouchpointId("");
        setEditingLocationId(null);
        setF((current) => ({
          ...current,
          location: "",
          placeId: "",
          whatsapp: "",
        }));
      } else if (kind === "table" || kind === "table-update") {
        const touchpoint = data as Touchpoint;
        setTouchpointId(touchpoint.id);
        setEditingTouchpointId(null);
        setF((current) => ({ ...current, table: "", code: "" }));
      } else {
        const createdQr = data as CreatedQrCode;
        setQr(createdQr);
        setSavedQrLinks((current) => {
          const next = { ...current, [createdQr.id]: createdQr.surveyUrl };
          localStorage.setItem("review-platform:qr-links", JSON.stringify(next));
          return next;
        });
      }
      await cache.invalidateQueries();
    },
  });
  const statusMutation = useMutation({
    mutationFn: ({
      kind,
      id,
      isActive,
    }: {
      kind: "businesses" | "locations" | "touchpoints";
      id: string;
      isActive: boolean;
    }) =>
      apiFetch<void>(`/api/v1/${kind}/${id}/active`, {
        method: "PATCH",
        body: JSON.stringify({ isActive }),
      }),
    onSuccess: async () => cache.invalidateQueries(),
  });
  const changeStatus = (
    kind: "businesses" | "locations" | "touchpoints",
    id: string,
    isActive: boolean,
  ) => {
    if (
      isActive ||
      window.confirm("Bu kayıt kaldırılacak ve yeni işlemlerde kullanılamayacak. Devam edilsin mi?")
    )
      statusMutation.mutate({ kind, id, isActive });
  };
  const successCopy: Record<string, { title: string; next: string }> = {
    business: {
      title: "İşletme başarıyla eklendi",
      next: "İşletme otomatik seçildi. Şimdi 2. adımdan şubenizi ekleyin.",
    },
    location: {
      title: "Şube başarıyla eklendi",
      next: "Şube otomatik seçildi. Şimdi 3. adımdan masanızı ekleyin.",
    },
    table: {
      title: "Masa başarıyla eklendi",
      next: "Masa otomatik seçildi. Şimdi 4. adımdan güvenli QR kodunu üretin.",
    },
    qr: {
      title: "QR kod başarıyla üretildi",
      next: "QR görselini indirip ilgili masaya yerleştirebilirsiniz.",
    },
    "business-update": { title: "İşletme güncellendi", next: "Değişiklikler kaydedildi." },
    "location-update": { title: "Şube güncellendi", next: "Değişiklikler kaydedildi." },
    "table-update": { title: "Masa güncellendi", next: "Değişiklikler kaydedildi." },
  };
  const download = async (surveyUrl: string, tokenPrefix: string) => {
    const a = document.createElement("a");
    a.href = await QRCode.toDataURL(surveyUrl, {
      width: 1000,
      margin: 3,
      errorCorrectionLevel: "H",
    });
    a.download = `review-qr-${tokenPrefix}.png`;
    a.click();
  };
  return (
    <>
      <Title
        title="İşletme ve QR kurulumu"
        subtitle="İşletme → şube → masa hiyerarşisini yönetin."
      />
      <div className="mb-5 grid gap-3 rounded-2xl border border-sky-200 bg-sky-50 p-4 sm:grid-cols-[auto_1fr] sm:items-start sm:p-5">
        <span className="flex size-10 items-center justify-center rounded-xl bg-white text-sky-700 shadow-sm">
          <TableProperties className="size-5" />
        </span>
        <div>
          <h2 className="font-bold text-slate-900">Her masa için ayrı QR önerilir</h2>
          <p className="mt-1 text-sm leading-6 text-slate-600">
            Böylece değerlendirmenin hangi şube ve masadan geldiğini görürsünüz. Her masayı bir kez
            ekleyip o masaya özel QR'ı indirerek masanın üzerine yerleştirin.
          </p>
        </div>
      </div>
      {completedStep && (
        <div
          role="status"
          className="mb-5 flex items-start gap-3 rounded-2xl border border-emerald-200 bg-emerald-50 p-4 text-emerald-950 shadow-sm sm:p-5"
        >
          <span className="flex size-9 shrink-0 items-center justify-center rounded-full bg-emerald-600 text-white">
            <CheckCircle2 className="size-5" />
          </span>
          <div>
            <p className="font-bold">{successCopy[completedStep].title}</p>
            <p className="mt-1 text-sm leading-6 text-emerald-800">
              {successCopy[completedStep].next}
            </p>
          </div>
        </div>
      )}
      {(mutate.error || statusMutation.error) && (
        <ErrorBox error={mutate.error || statusMutation.error} />
      )}
      <div className="grid gap-4 xl:grid-cols-2">
        <Card title="1. İşletme">
          <Input label="Ad" value={f.business} set={(business) => setF({ ...f, business })} />
          <Input
            label="Slug"
            value={f.slug}
            set={(slug) => setF({ ...f, slug: slug.toLowerCase().replace(/[^a-z0-9-]/g, "") })}
          />
          <Action
            disabled={!f.business || !f.slug || mutate.isPending}
            success={completedStep === (editingBusinessId ? "business-update" : "business")}
            onClick={() => mutate.mutate(editingBusinessId ? "business-update" : "business")}
          >
            {editingBusinessId ? "Değişiklikleri kaydet" : "İşletme ekle"}
          </Action>
          {editingBusinessId && (
            <button
              type="button"
              onClick={() => {
                setEditingBusinessId(null);
                setF((current) => ({ ...current, business: "", slug: "" }));
              }}
              className="text-sm font-semibold text-slate-500 underline"
            >
              Düzenlemeyi iptal et
            </button>
          )}
          <SetupRecordList
            empty="Henüz işletme eklenmedi."
            records={(businesses.data || []).map((item) => ({
              id: item.id,
              title: item.name,
              subtitle: item.slug,
              isActive: item.isActive,
              onEdit: () => {
                setEditingBusinessId(item.id);
                setF((current) => ({ ...current, business: item.name, slug: item.slug }));
              },
              onToggle: () => changeStatus("businesses", item.id, !item.isActive),
            }))}
          />
        </Card>
        <Card title="2. Şube">
          <Select
            label="İşletme"
            value={businessId}
            set={setBusinessId}
            options={businesses.data?.filter((x) => x.isActive).map((x) => [x.id, x.name]) || []}
          />
          <Input label="Şube adı" value={f.location} set={(location) => setF({ ...f, location })} />
          <Input
            label="Google Place ID (isteğe bağlı)"
            value={f.placeId}
            set={(placeId) => setF({ ...f, placeId })}
            placeholder="Örn. ChIJ..."
            helper="Google yorum bağlantısının doğru şubeye açılması için kullanılır."
          />
          <details className="group rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm">
            <summary className="flex cursor-pointer list-none items-center justify-between gap-3 font-bold text-amber-950">
              <span className="flex items-center gap-2">
                <CircleHelp className="size-4 shrink-0" /> Place ID nasıl alınır?
              </span>
              <span className="text-xs font-semibold text-amber-700 group-open:hidden">Göster</span>
              <span className="hidden text-xs font-semibold text-amber-700 group-open:inline">
                Gizle
              </span>
            </summary>
            <ol className="mt-3 list-decimal space-y-2 pl-5 leading-5 text-amber-900">
              <li>Google'ın resmi Place ID Finder aracını açın.</li>
              <li>İşletmenin adını aratıp adresi doğru olan şubeyi seçin.</li>
              <li>Gösterilen Place ID değerini kopyalayıp yukarıdaki alana yapıştırın.</li>
            </ol>
            <a
              href="https://developers.google.com/maps/documentation/places/web-service/place-id?hl=tr#find-id"
              target="_blank"
              rel="noreferrer"
              className="mt-4 inline-flex min-h-11 w-full items-center justify-center gap-2 rounded-xl bg-amber-400 px-4 py-2.5 text-center font-bold text-slate-950 transition hover:bg-amber-300 sm:w-auto"
            >
              Google Place ID Finder'ı aç
              <ExternalLink className="size-4" />
            </a>
          </details>
          <Input
            label="WhatsApp numarası"
            value={f.whatsapp}
            set={(whatsapp) => setF({ ...f, whatsapp })}
            placeholder="Örn. 905551112233"
          />
          <Action
            disabled={!businessId || !f.location || mutate.isPending}
            success={completedStep === (editingLocationId ? "location-update" : "location")}
            onClick={() => mutate.mutate(editingLocationId ? "location-update" : "location")}
          >
            {editingLocationId ? "Değişiklikleri kaydet" : "Şube ekle"}
          </Action>
          {editingLocationId && (
            <button
              type="button"
              onClick={() => {
                setEditingLocationId(null);
                setF((current) => ({ ...current, location: "", placeId: "", whatsapp: "" }));
              }}
              className="text-sm font-semibold text-slate-500 underline"
            >
              Düzenlemeyi iptal et
            </button>
          )}
          <SetupRecordList
            empty="Henüz şube eklenmedi."
            records={(locations.data || [])
              .filter((item) => !businessId || item.businessId === businessId)
              .map((item) => ({
                id: item.id,
                title: item.name,
                subtitle: item.googlePlaceId || item.whatsappNumber || "Yönlendirme bilgisi yok",
                isActive: item.isActive,
                onEdit: () => {
                  setBusinessId(item.businessId);
                  setEditingLocationId(item.id);
                  setF((current) => ({
                    ...current,
                    location: item.name,
                    placeId: item.googlePlaceId || "",
                    whatsapp: item.whatsappNumber || "",
                  }));
                },
                onToggle: () => changeStatus("locations", item.id, !item.isActive),
              }))}
          />
        </Card>
        <Card title="3. Masa">
          <Select
            label="Şube"
            value={locationId}
            set={setLocationId}
            options={
              locations.data
                ?.filter((x) => x.isActive && (!businessId || x.businessId === businessId))
                .map((x) => [x.id, x.name]) || []
            }
          />
          <div className="rounded-xl bg-slate-50 p-4 text-sm leading-6 text-slate-600">
            <b className="text-slate-900">Masa adı</b> panelde göreceğiniz anlaşılır addır; örneğin
            “Masa 12” veya “Bahçe 3”. <b className="text-slate-900">Kod</b> ise kısa ve benzersiz
            tanımdır; örneğin “M12” veya “B3”.
          </div>
          <Input
            label="Masa adı"
            value={f.table}
            set={(table) => setF({ ...f, table })}
            placeholder="Örn. Masa 12"
            helper="Müşteri bu adı görmez; raporlarda masayı ayırt etmenizi sağlar."
          />
          <Input
            label="Masa kodu"
            value={f.code}
            set={(code) => setF({ ...f, code: code.toUpperCase() })}
            placeholder="Örn. M12"
            helper="Seçilen şube içinde kısa ve benzersiz bir kod kullanın."
          />
          <Action
            disabled={!locationId || !f.table || !f.code || mutate.isPending}
            success={completedStep === (editingTouchpointId ? "table-update" : "table")}
            onClick={() => mutate.mutate(editingTouchpointId ? "table-update" : "table")}
          >
            {editingTouchpointId ? "Değişiklikleri kaydet" : "Masa ekle"}
          </Action>
          {editingTouchpointId && (
            <button
              type="button"
              onClick={() => {
                setEditingTouchpointId(null);
                setF((current) => ({ ...current, table: "", code: "" }));
              }}
              className="text-sm font-semibold text-slate-500 underline"
            >
              Düzenlemeyi iptal et
            </button>
          )}
          <SetupRecordList
            empty="Henüz masa eklenmedi."
            records={(touchpoints.data || [])
              .filter((item) => !locationId || item.locationId === locationId)
              .map((item) => ({
                id: item.id,
                title: item.name,
                subtitle: item.code,
                isActive: item.isActive,
                onEdit: () => {
                  setLocationId(item.locationId);
                  setEditingTouchpointId(item.id);
                  setF((current) => ({ ...current, table: item.name, code: item.code }));
                },
                onToggle: () => changeStatus("touchpoints", item.id, !item.isActive),
              }))}
          />
        </Card>
        <Card title="4. Güvenli QR">
          <Select
            label="Masa"
            value={touchpointId}
            set={setTouchpointId}
            options={
              touchpoints.data
                ?.filter((x) => x.isActive && (!locationId || x.locationId === locationId))
                .map((x) => [x.id, `${x.name} (${x.code})`]) || []
            }
          />
          <Action
            disabled={!touchpointId || mutate.isPending}
            success={completedStep === "qr"}
            onClick={() => mutate.mutate("qr")}
          >
            QR üret
          </Action>
          {qr && (
            <div className="rounded-xl bg-emerald-50 p-4 text-sm text-emerald-900">
              <b>Bu URL yalnızca bir kez gösterilir.</b>
              <p className="mt-2 break-all text-xs">{qr.surveyUrl}</p>
              <button
                onClick={() => void download(qr.surveyUrl, qr.tokenPrefix)}
                className="mt-3 flex gap-2 rounded-lg bg-emerald-700 px-3 py-2 font-bold text-white"
              >
                <Download className="size-4" />
                PNG indir
              </button>
            </div>
          )}
          <div className="border-t pt-4">
            <p className="mb-2 text-xs font-bold uppercase tracking-wide text-slate-400">
              Kayıtlı QR kodları
            </p>
            {qrCodes.isPending ? (
              <p className="text-sm text-slate-500">QR kayıtları yükleniyor…</p>
            ) : qrCodes.isError ? (
              <ErrorBox error={qrCodes.error} />
            ) : qrCodes.data.length === 0 ? (
              <p className="rounded-xl bg-slate-50 p-3 text-sm text-slate-500">
                Henüz QR üretilmedi.
              </p>
            ) : (
              <div className="space-y-2">
                {qrCodes.data
                  .filter((item) => !touchpointId || item.touchpointId === touchpointId)
                  .map((item) => {
                    const link = savedQrLinks[item.id];
                    const table = touchpoints.data?.find((x) => x.id === item.touchpointId);
                    return (
                      <div key={item.id} className="rounded-xl border bg-white p-3">
                        <div className="flex flex-wrap items-center justify-between gap-2">
                          <div>
                            <p className="text-sm font-bold">{table?.name || "Masa"}</p>
                            <p className="text-xs text-slate-500">Kod: {item.tokenPrefix}</p>
                          </div>
                          <span
                            className={`rounded-full px-2 py-1 text-[10px] font-bold ${item.isActive ? "bg-emerald-50 text-emerald-700" : "bg-slate-100 text-slate-500"}`}
                          >
                            {item.isActive ? "Aktif" : "İptal edildi"}
                          </span>
                        </div>
                        {link ? (
                          <>
                            <a
                              href={link}
                              target="_blank"
                              rel="noreferrer"
                              className="mt-2 block break-all text-xs font-semibold text-sky-700 underline"
                            >
                              {link}
                            </a>
                            <div className="mt-3 grid grid-cols-2 gap-2">
                              <button
                                type="button"
                                onClick={() => void navigator.clipboard.writeText(link)}
                                className="inline-flex min-h-10 items-center justify-center gap-2 rounded-lg border text-xs font-bold"
                              >
                                <Copy className="size-3.5" /> Linki kopyala
                              </button>
                              <button
                                type="button"
                                onClick={() => void download(link, item.tokenPrefix)}
                                className="inline-flex min-h-10 items-center justify-center gap-2 rounded-lg bg-emerald-700 px-2 text-xs font-bold text-white"
                              >
                                <Download className="size-3.5" /> PNG indir
                              </button>
                            </div>
                          </>
                        ) : (
                          <p className="mt-2 rounded-lg bg-amber-50 p-2 text-xs leading-5 text-amber-900">
                            Bu eski QR’ın linki güvenlik nedeniyle saklanmamış. Masayı seçip yeni QR
                            ürettiğinizde link ve indirme butonu burada görünecek.
                          </p>
                        )}
                      </div>
                    );
                  })}
              </div>
            )}
          </div>
        </Card>
      </div>
      <p className="mt-4 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
        Yeni QR üretildiğinde aynı masanın önceki aktif kodu iptal edilir.
      </p>
    </>
  );
}

function Title({ title, subtitle }: { title: string; subtitle: string }) {
  return (
    <div className="mb-6">
      <h1 className="font-display text-2xl font-bold">{title}</h1>
      <p className="text-sm text-slate-500">{subtitle}</p>
    </div>
  );
}
function Loading({ full = false }: { full?: boolean }) {
  return (
    <div
      className={`grid place-items-center ${full ? "min-h-screen" : "min-h-48 rounded-2xl border bg-white"}`}
    >
      <Loader2 className="animate-spin text-amber-500" />
    </div>
  );
}
function ErrorBox({ error }: { error: unknown }) {
  return (
    <div className="mb-4 rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-800">
      {error instanceof Error ? error.message : "İşlem tamamlanamadı."}
    </div>
  );
}
function Empty() {
  return (
    <div className="rounded-2xl border border-dashed bg-white p-10 text-center text-sm text-slate-500">
      Kayıt bulunamadı.
    </div>
  );
}
function Card({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="space-y-4 rounded-2xl border bg-white p-5 shadow-sm">
      <h2 className="font-bold">{title}</h2>
      {children}
    </section>
  );
}
function Input({
  label,
  value,
  set,
  type = "text",
  placeholder,
  helper,
}: {
  label: string;
  value: string;
  set: (v: string) => void;
  type?: string;
  placeholder?: string;
  helper?: string;
}) {
  return (
    <label className="block text-sm font-semibold">
      {label}
      <input
        type={type}
        maxLength={type === "email" ? 256 : 300}
        autoComplete={type === "email" ? "email" : undefined}
        value={value}
        onChange={(e) => set(e.target.value)}
        placeholder={placeholder}
        className="mt-1 min-h-11 w-full rounded-xl border p-2.5 font-normal"
      />
      {helper && (
        <span className="mt-1.5 block text-xs font-normal leading-5 text-slate-500">{helper}</span>
      )}
    </label>
  );
}
function Select({
  label,
  value,
  set,
  options,
}: {
  label: string;
  value: string;
  set: (v: string) => void;
  options: string[][];
}) {
  return (
    <label className="block text-sm font-semibold">
      {label}
      <select
        value={value}
        onChange={(e) => set(e.target.value)}
        className="mt-1 w-full rounded-xl border bg-white p-2.5 font-normal"
      >
        <option value="">Seçin</option>
        {options.map(([v, l]) => (
          <option key={v} value={v}>
            {l}
          </option>
        ))}
      </select>
    </label>
  );
}
function SetupRecordList({
  records,
  empty,
}: {
  records: Array<{
    id: string;
    title: string;
    subtitle: string;
    isActive: boolean;
    onEdit: () => void;
    onToggle: () => void;
  }>;
  empty: string;
}) {
  return (
    <div className="border-t pt-4">
      <p className="mb-2 text-xs font-bold uppercase tracking-wide text-slate-400">
        Kayıtlı olanlar
      </p>
      {records.length === 0 ? (
        <p className="rounded-xl bg-slate-50 p-3 text-sm text-slate-500">{empty}</p>
      ) : (
        <div className="space-y-2">
          {records.map((record) => (
            <div
              key={record.id}
              className={`flex flex-col gap-3 rounded-xl border p-3 sm:flex-row sm:items-center sm:justify-between ${record.isActive ? "bg-white" : "bg-slate-50 opacity-70"}`}
            >
              <div className="min-w-0">
                <div className="flex flex-wrap items-center gap-2">
                  <p className="truncate text-sm font-bold">{record.title}</p>
                  <span
                    className={`rounded-full px-2 py-0.5 text-[10px] font-bold ${record.isActive ? "bg-emerald-50 text-emerald-700" : "bg-slate-200 text-slate-600"}`}
                  >
                    {record.isActive ? "Aktif" : "Kaldırıldı"}
                  </span>
                </div>
                <p className="mt-0.5 truncate text-xs text-slate-500">{record.subtitle}</p>
              </div>
              <div className="flex shrink-0 gap-2">
                <button
                  type="button"
                  onClick={record.onEdit}
                  className="inline-flex min-h-9 flex-1 items-center justify-center gap-1.5 rounded-lg border bg-white px-3 text-xs font-bold sm:flex-none"
                >
                  <Pencil className="size-3.5" /> Düzenle
                </button>
                <button
                  type="button"
                  onClick={record.onToggle}
                  className={`inline-flex min-h-9 flex-1 items-center justify-center gap-1.5 rounded-lg px-3 text-xs font-bold sm:flex-none ${record.isActive ? "border border-red-200 bg-red-50 text-red-700" : "border border-emerald-200 bg-emerald-50 text-emerald-700"}`}
                >
                  {record.isActive ? (
                    <>
                      <Trash2 className="size-3.5" /> Kaldır
                    </>
                  ) : (
                    <>
                      <RotateCcw className="size-3.5" /> Geri al
                    </>
                  )}
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
function Action({
  children,
  disabled,
  success = false,
  onClick,
}: {
  children: ReactNode;
  disabled: boolean;
  success?: boolean;
  onClick: () => void;
}) {
  return (
    <button
      disabled={disabled}
      onClick={onClick}
      className={`flex min-h-11 items-center justify-center gap-2 rounded-xl px-4 py-2.5 text-sm font-bold text-white transition-colors disabled:opacity-40 ${success ? "bg-emerald-600" : "bg-slate-950 hover:bg-slate-800"}`}
    >
      {success ? <CheckCircle2 className="size-4" /> : <Plus className="size-4" />}
      {success ? "Eklendi" : children}
    </button>
  );
}
