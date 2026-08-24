import { createFileRoute } from "@tanstack/react-router";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useMemo, useState } from "react";
import {
  AlertCircle,
  CheckCircle2,
  ExternalLink,
  Loader2,
  MessageCircle,
  RefreshCw,
  ShieldCheck,
  Star,
  Store,
} from "lucide-react";
import { publicApiFetch } from "@/lib/api";
import type { FeedbackSubmissionResult, PublicSurvey, SurveySession } from "@/lib/api-types";
import { feedbackSchema, isValid, validate } from "@/lib/validation";

export const Route = createFileRoute("/survey/$qrToken")({
  head: () => ({
    meta: [
      { title: "Deneyiminizi Değerlendirin" },
      {
        name: "description",
        content: "Deneyiminizi güvenli ve hızlı şekilde işletmeyle paylaşın.",
      },
      { name: "robots", content: "noindex, nofollow" },
    ],
  }),
  component: SurveyPage,
});

const ratingLabels: Record<number, string> = {
  1: "Kötü",
  2: "Zayıf",
  3: "Ortalama",
  4: "İyi",
  5: "Mükemmel",
};

const categoryLabels: Record<string, string> = {
  Service: "Hizmet",
  FoodQuality: "Lezzet",
  Cleanliness: "Temizlik",
  Speed: "Hız",
  Price: "Fiyat",
  Staff: "Personel",
  Other: "Diğer",
};

const surveyDeviceKey = "review-platform:survey-device";

function getSurveyDeviceIdentifier() {
  try {
    const existing = localStorage.getItem(surveyDeviceKey);
    if (existing) return existing;
    const identifier = crypto.randomUUID();
    localStorage.setItem(surveyDeviceKey, identifier);
    return identifier;
  } catch {
    const existing = sessionStorage.getItem(surveyDeviceKey);
    if (existing) return existing;
    const identifier = crypto.randomUUID();
    sessionStorage.setItem(surveyDeviceKey, identifier);
    return identifier;
  }
}

function SurveyPage() {
  const { qrToken } = Route.useParams();
  const [rating, setRating] = useState<number | null>(null);
  const [hoverRating, setHoverRating] = useState<number | null>(null);
  const [message, setMessage] = useState("");
  const [categories, setCategories] = useState<string[]>([]);
  const [contactEmail, setContactEmail] = useState("");
  const [contactPhone, setContactPhone] = useState("");
  const [contactConsent, setContactConsent] = useState(false);
  const [result, setResult] = useState<FeedbackSubmissionResult | null>(null);

  const surveyQuery = useQuery({
    queryKey: ["public-survey", qrToken],
    queryFn: () =>
      publicApiFetch<PublicSurvey>(`/api/v1/public/surveys/${encodeURIComponent(qrToken)}`),
    retry: false,
  });

  const submitMutation = useMutation({
    mutationFn: async (selectedRating?: number) => {
      const submittedRating = selectedRating ?? rating;
      if (!submittedRating) throw new Error("Lütfen puan seçin.");
      const isDirectGoogleFlow = submittedRating >= 4;
      const feedback = validate(feedbackSchema, {
        rating: submittedRating,
        message: isDirectGoogleFlow ? null : message.trim() || null,
        categories: isDirectGoogleFlow ? [] : categories,
        contactEmail: isDirectGoogleFlow ? null : contactEmail.trim() || null,
        contactPhone: isDirectGoogleFlow ? null : contactPhone.trim() || null,
        contactConsent: isDirectGoogleFlow ? false : contactConsent,
      });
      const session = await publicApiFetch<SurveySession>(
        `/api/v1/public/surveys/${encodeURIComponent(qrToken)}/sessions`,
        {
          method: "POST",
          body: JSON.stringify({ deviceIdentifier: getSurveyDeviceIdentifier() }),
        },
      );
      const submission = await publicApiFetch<FeedbackSubmissionResult>(
        "/api/v1/public/survey-sessions/feedback",
        {
          method: "POST",
          body: JSON.stringify({
            sessionToken: session.sessionToken,
            ...feedback,
            consentTextVersion:
              !isDirectGoogleFlow && contactConsent
                ? surveyQuery.data?.legal.consentTextVersion
                : null,
          }),
        },
      );
      return { submission, sessionToken: session.sessionToken, submittedRating };
    },
    onSuccess: ({ submission, sessionToken, submittedRating }) => {
      sessionStorage.setItem(`survey-session:${qrToken}`, sessionToken);
      setResult(submission);
      if (submittedRating >= 4 && submission.googleReviewUrl) {
        void publicApiFetch<void>("/api/v1/public/survey-sessions/review-link-click", {
          method: "POST",
          body: JSON.stringify({ sessionToken }),
          keepalive: true,
        });
        window.location.assign(submission.googleReviewUrl);
      }
    },
  });

  const activeRating = hoverRating ?? rating;
  const isDirectGoogleFlow = rating !== null && rating >= 4;
  const canSubmit =
    rating !== null &&
    isValid(feedbackSchema, {
      rating,
      message: message.trim() || null,
      categories,
      contactEmail: contactEmail.trim() || null,
      contactPhone: contactPhone.trim() || null,
      contactConsent,
    });
  const businessName = surveyQuery.data?.business.businessName;
  const subtitle = useMemo(() => {
    if (!surveyQuery.data) return "Deneyiminizi paylaşın";
    return `${surveyQuery.data.location.locationName} · ${surveyQuery.data.touchpoint.touchpointName}`;
  }, [surveyQuery.data]);

  const trackAndOpenGoogle = () => {
    if (!result?.googleReviewUrl) return;
    window.open(result.googleReviewUrl, "_blank", "noopener,noreferrer");
    const sessionToken = sessionStorage.getItem(`survey-session:${qrToken}`);
    if (sessionToken) {
      void publicApiFetch<void>("/api/v1/public/survey-sessions/review-link-click", {
        method: "POST",
        body: JSON.stringify({ sessionToken }),
      });
    }
  };

  if (surveyQuery.isPending)
    return (
      <CenteredState
        icon={<Loader2 className="size-8 animate-spin" />}
        title="İşletme bilgileri yükleniyor"
      />
    );

  if (surveyQuery.isError) {
    return (
      <CenteredState
        icon={<AlertCircle className="size-8" />}
        title="Bu QR kod kullanılamıyor"
        description="Kod iptal edilmiş, süresi dolmuş veya geçersiz olabilir. İşletme personelinden güncel QR kodu isteyin."
        action={
          <button
            onClick={() => void surveyQuery.refetch()}
            className="inline-flex items-center gap-2 rounded-xl bg-slate-900 px-4 py-2.5 text-sm font-semibold text-white"
          >
            <RefreshCw className="size-4" /> Tekrar dene
          </button>
        }
      />
    );
  }

  return (
    <main className="min-h-screen bg-[radial-gradient(circle_at_top,_rgba(251,191,36,0.13),_transparent_35%),linear-gradient(to_bottom,#f8fafc,#f1f5f9)] px-4 py-8 sm:py-12">
      <div className="mx-auto w-full max-w-md">
        <header className="mb-5 text-center">
          <div className="mx-auto flex size-16 items-center justify-center rounded-2xl bg-slate-900 shadow-lg shadow-slate-900/20">
            <Store className="size-7 text-amber-400" />
          </div>
          <h1 className="mt-4 font-display text-2xl font-bold text-slate-900">{businessName}</h1>
          <p className="mt-1 text-sm text-slate-500">{subtitle}</p>
        </header>

        <section
          className="rounded-3xl border border-white/70 bg-white p-6 shadow-xl shadow-slate-900/7 sm:p-8"
          aria-live="polite"
        >
          {!rating && !result && (
            <div className="text-center">
              <p className="font-display text-xl font-semibold text-slate-800">
                Bugünkü deneyiminiz nasıldı?
              </p>
              <p className="mt-1 text-sm text-slate-500">Yıldızlara dokunarak puanlayın</p>
              <div className="mt-7 flex justify-between gap-1">
                {[1, 2, 3, 4, 5].map((value) => {
                  const filled = activeRating !== null && value <= activeRating;
                  return (
                    <button
                      key={value}
                      type="button"
                      aria-label={`${value} yıldız — ${ratingLabels[value]}`}
                      disabled={submitMutation.isPending}
                      onClick={() => {
                        setRating(value);
                        if (value >= 4) submitMutation.mutate(value);
                      }}
                      onMouseEnter={() => setHoverRating(value)}
                      onMouseLeave={() => setHoverRating(null)}
                      className="rounded-xl p-1.5 transition-transform hover:scale-110 focus:outline-none focus:ring-2 focus:ring-amber-400"
                    >
                      <Star
                        className={`size-10 transition-colors ${filled ? "fill-amber-400 text-amber-400" : "fill-slate-100 text-slate-300"}`}
                      />
                    </button>
                  );
                })}
              </div>
              <p className="mt-4 h-5 text-sm font-semibold text-amber-600">
                {activeRating ? ratingLabels[activeRating] : ""}
              </p>
            </div>
          )}

          {isDirectGoogleFlow && !result && (
            <div className="text-center">
              {submitMutation.isPending ? (
                <>
                  <Loader2 className="mx-auto size-10 animate-spin text-emerald-600" />
                  <h2 className="mt-5 font-display text-xl font-bold text-slate-800">
                    Google'a yönlendiriliyorsunuz
                  </h2>
                  <p className="mt-2 text-sm text-slate-500">Lütfen kısa bir süre bekleyin…</p>
                </>
              ) : (
                <>
                  <AlertCircle className="mx-auto size-10 text-rose-600" />
                  <h2 className="mt-5 font-display text-xl font-bold text-slate-800">
                    Yönlendirme tamamlanamadı
                  </h2>
                  <p role="alert" className="mt-2 text-sm leading-relaxed text-rose-700">
                    {submitMutation.error instanceof Error
                      ? submitMutation.error.message
                      : "Lütfen daha sonra tekrar deneyin."}
                  </p>
                  <button
                    type="button"
                    onClick={() => {
                      setRating(null);
                      submitMutation.reset();
                    }}
                    className="mt-5 text-sm font-semibold text-slate-600 underline underline-offset-4"
                  >
                    Puanı değiştir
                  </button>
                </>
              )}
            </div>
          )}

          {rating && rating <= 3 && !result && (
            <form
              onSubmit={(event) => {
                event.preventDefault();
                submitMutation.mutate();
              }}
            >
              <div className="flex items-start justify-between gap-4">
                <div>
                  <p className="font-display text-xl font-semibold text-slate-800">
                    Biraz daha anlatır mısınız?
                  </p>
                  <p className="mt-1 text-sm text-slate-500">
                    Yorumunuz işletmenin hizmetini geliştirmesine yardımcı olur.
                  </p>
                </div>
                <button
                  type="button"
                  onClick={() => setRating(null)}
                  className="shrink-0 text-xs font-semibold text-slate-500 underline underline-offset-4"
                >
                  Puanı değiştir
                </button>
              </div>

              <div className="mt-5 flex items-center gap-1" aria-label={`${rating} yıldız`}>
                {[1, 2, 3, 4, 5].map((value) => (
                  <Star
                    key={value}
                    className={`size-5 ${value <= rating ? "fill-amber-400 text-amber-400" : "fill-slate-100 text-slate-300"}`}
                  />
                ))}
                <span className="ml-2 text-sm font-semibold text-slate-700">
                  {ratingLabels[rating]}
                </span>
              </div>

              <fieldset className="mt-6">
                <legend className="text-sm font-semibold text-slate-700">
                  Hangi konular öne çıktı?
                </legend>
                <div className="mt-2 flex flex-wrap gap-2">
                  {surveyQuery.data.categories.map((category) => {
                    const selected = categories.includes(category);
                    return (
                      <button
                        key={category}
                        type="button"
                        aria-pressed={selected}
                        onClick={() =>
                          setCategories((current) =>
                            selected
                              ? current.filter((item) => item !== category)
                              : [...current, category],
                          )
                        }
                        className={`rounded-full border px-3 py-1.5 text-xs font-semibold transition-colors ${selected ? "border-emerald-600 bg-emerald-50 text-emerald-700" : "border-slate-200 bg-white text-slate-600 hover:bg-slate-50"}`}
                      >
                        {categoryLabels[category] ?? category}
                      </button>
                    );
                  })}
                </div>
              </fieldset>

              <label
                className="mt-5 block text-sm font-semibold text-slate-700"
                htmlFor="feedback-message"
              >
                Yorumunuz <span className="font-normal text-slate-400">(isteğe bağlı)</span>
              </label>
              <textarea
                id="feedback-message"
                value={message}
                maxLength={1000}
                rows={4}
                onChange={(event) => setMessage(event.target.value)}
                placeholder="Deneyiminizi paylaşın…"
                className="mt-2 w-full resize-none rounded-2xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm outline-none transition focus:border-emerald-500 focus:bg-white focus:ring-2 focus:ring-emerald-500/20"
              />
              <p className="mt-1 text-right text-xs text-slate-400">{message.length}/1000</p>

              {rating <= 3 && (
                <div className="mt-5 rounded-2xl border border-rose-100 bg-rose-50/60 p-4">
                  <p className="text-sm font-semibold text-slate-800">
                    İşletmenin size ulaşmasını ister misiniz?
                  </p>
                  <div className="mt-3 grid gap-2 sm:grid-cols-2">
                    <input
                      value={contactEmail}
                      onChange={(e) => setContactEmail(e.target.value)}
                      type="email"
                      maxLength={256}
                      autoComplete="email"
                      placeholder="E-posta"
                      className="rounded-xl border border-slate-200 bg-white px-3 py-2.5 text-sm outline-none focus:ring-2 focus:ring-emerald-500/20"
                    />
                    <input
                      value={contactPhone}
                      onChange={(e) => setContactPhone(e.target.value)}
                      type="tel"
                      maxLength={30}
                      autoComplete="tel"
                      placeholder="Telefon"
                      className="rounded-xl border border-slate-200 bg-white px-3 py-2.5 text-sm outline-none focus:ring-2 focus:ring-emerald-500/20"
                    />
                  </div>
                  {(contactEmail || contactPhone) && (
                    <label className="mt-3 flex items-start gap-2 text-xs leading-relaxed text-slate-600">
                      <input
                        type="checkbox"
                        checked={contactConsent}
                        onChange={(e) => setContactConsent(e.target.checked)}
                        className="mt-0.5 size-4 rounded border-slate-300 text-emerald-600"
                      />
                      İşletmenin bu geri bildirim hakkında benimle iletişime geçmesine izin
                      veriyorum.{" "}
                      <a href="/privacy" target="_blank" className="underline">
                        Aydınlatma metni
                      </a>
                    </label>
                  )}
                </div>
              )}

              {submitMutation.isError && (
                <p
                  role="alert"
                  className="mt-4 rounded-xl bg-rose-50 px-3 py-2 text-sm text-rose-700"
                >
                  {submitMutation.error instanceof Error
                    ? submitMutation.error.message
                    : "Geri bildirim gönderilemedi."}
                </p>
              )}

              <button
                disabled={!canSubmit || submitMutation.isPending}
                type="submit"
                className="mt-5 inline-flex w-full items-center justify-center gap-2 rounded-2xl bg-emerald-600 px-5 py-3.5 text-sm font-semibold text-white shadow-lg shadow-emerald-600/20 transition hover:bg-emerald-700 disabled:cursor-not-allowed disabled:opacity-50"
              >
                {submitMutation.isPending ? (
                  <>
                    <Loader2 className="size-4 animate-spin" /> Gönderiliyor…
                  </>
                ) : (
                  "Geri bildirimi gönder"
                )}
              </button>
            </form>
          )}

          {result && (
            <div className="text-center">
              <div className="mx-auto flex size-20 items-center justify-center rounded-full bg-emerald-50">
                <CheckCircle2 className="size-10 text-emerald-600" />
              </div>
              <h2 className="mt-5 font-display text-2xl font-bold text-slate-800">
                Teşekkür ederiz
              </h2>
              <p className="mt-2 text-sm leading-relaxed text-slate-500">
                Geri bildiriminiz işletmeye güvenli şekilde iletildi.
              </p>

              {rating !== null && rating >= 4 && result.googleReviewUrl && (
                <button
                  onClick={trackAndOpenGoogle}
                  type="button"
                  className="mt-6 inline-flex w-full items-center justify-center gap-2 rounded-2xl bg-slate-900 px-5 py-3.5 text-sm font-semibold text-white transition hover:bg-slate-800"
                >
                  <ExternalLink className="size-4" /> Google’da değerlendirin
                </button>
              )}
              {rating !== null && rating >= 4 && !result.googleReviewUrl && (
                <p className="mt-5 rounded-xl bg-amber-50 p-3 text-sm text-amber-900">
                  Bu şube için Google değerlendirme bağlantısı henüz tanımlanmamış. Geri
                  bildiriminiz işletmeye iletildi.
                </p>
              )}
              {result.privateContactUrl && (
                <p className="mt-4 rounded-xl bg-amber-50 p-3 text-xs text-amber-900">
                  WhatsApp’a geçtiğinizde telefon numaranız ve mesajınız Meta/WhatsApp tarafından
                  kendi koşullarına göre işlenebilir. Devam etmek zorunlu değildir.
                </p>
              )}
              {result.privateContactUrl && (
                <a
                  href={result.privateContactUrl}
                  target="_blank"
                  rel="noreferrer"
                  className="mt-3 inline-flex w-full items-center justify-center gap-2 rounded-2xl border border-emerald-200 bg-emerald-50 px-5 py-3.5 text-sm font-semibold text-emerald-700 transition hover:bg-emerald-100"
                >
                  <MessageCircle className="size-4" /> İşletmeye WhatsApp’tan yazın
                </a>
              )}
              {rating !== null && rating >= 4 && result.googleReviewUrl && (
                <p className="mt-4 text-xs leading-relaxed text-slate-400">
                  Google değerlendirmesi isteğe bağlıdır.
                </p>
              )}
            </div>
          )}
        </section>

        <p className="mt-5 flex items-center justify-center gap-1.5 text-center text-xs text-slate-400">
          <ShieldCheck className="size-3.5" /> Geri bildiriminiz yalnızca ilgili işletmeyle
          paylaşılır.
        </p>
      </div>
    </main>
  );
}

function CenteredState({
  icon,
  title,
  description,
  action,
}: {
  icon: React.ReactNode;
  title: string;
  description?: string;
  action?: React.ReactNode;
}) {
  return (
    <main className="flex min-h-screen items-center justify-center bg-slate-50 px-4">
      <div className="w-full max-w-sm rounded-3xl border border-slate-200 bg-white p-8 text-center shadow-xl shadow-slate-900/5">
        <div className="mx-auto flex size-16 items-center justify-center rounded-2xl bg-slate-100 text-slate-600">
          {icon}
        </div>
        <h1 className="mt-5 font-display text-xl font-bold text-slate-800">{title}</h1>
        {description && (
          <p className="mt-2 text-sm leading-relaxed text-slate-500">{description}</p>
        )}
        {action && <div className="mt-5">{action}</div>}
      </div>
    </main>
  );
}
