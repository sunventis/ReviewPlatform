import { z } from "zod";

const requiredText = (label: string, max: number) =>
  z
    .string()
    .trim()
    .min(1, `${label} zorunludur.`)
    .max(max, `${label} en fazla ${max} karakter olabilir.`);
const slug = z
  .string()
  .trim()
  .min(2, "İşletme kodu en az 2 karakter olmalıdır.")
  .max(100, "İşletme kodu en fazla 100 karakter olabilir.")
  .regex(
    /^[a-z0-9]+(?:-[a-z0-9]+)*$/,
    "İşletme kodunda yalnızca küçük harf, rakam ve tek tire kullanın.",
  );
const email = z
  .string()
  .trim()
  .email("Geçerli bir e-posta adresi girin.")
  .max(256, "E-posta adresi en fazla 256 karakter olabilir.");
const strongPassword = z
  .string()
  .min(12, "Parola en az 12 karakter olmalıdır.")
  .max(128, "Parola en fazla 128 karakter olabilir.")
  .regex(/[A-Z]/, "Parolada en az bir büyük harf olmalıdır.")
  .regex(/[a-z]/, "Parolada en az bir küçük harf olmalıdır.")
  .regex(/[0-9]/, "Parolada en az bir rakam olmalıdır.")
  .regex(/[^A-Za-z0-9]/, "Parolada en az bir özel karakter olmalıdır.");

export const loginSchema = z.object({
  email,
  password: z
    .string()
    .min(1, "Parola zorunludur.")
    .max(128, "Parola en fazla 128 karakter olabilir."),
  tenantSlug: z.union([slug, z.literal("")]).optional(),
  rememberMe: z.boolean(),
});
export const accountEmailSchema = z.object({ email, tenantSlug: slug });
export const resetPasswordSchema = z.object({
  email,
  token: z.string().min(1, "Şifre sıfırlama bağlantısı geçersizdir."),
  newPassword: strongPassword,
});
export const emailTokenSchema = z.object({
  email,
  token: z.string().min(1, "Doğrulama bağlantısı geçersizdir."),
});
export const invitationAcceptanceSchema = z.object({
  token: z.string().min(1, "Davet bağlantısı geçersizdir."),
  displayName: requiredText("Ad soyad", 150).min(2, "Ad soyad en az 2 karakter olmalıdır."),
  password: strongPassword,
});
export const tenantCreateSchema = z.object({
  name: requiredText("İşletme adı", 200),
  slug,
  ownerEmail: email,
  ownerDisplayName: requiredText("Sahip adı", 150),
});
const membershipFieldsSchema = z.object({
  role: z.enum(["Manager", "Staff", "Analyst"]),
  allLocations: z.boolean(),
  locationIds: z.array(z.string().uuid("Şube bilgisi geçersizdir.")),
});
const hasLocationAccess = (value: { allLocations: boolean; locationIds: string[] }) =>
  value.allLocations || value.locationIds.length > 0;
export const invitationSchema = membershipFieldsSchema.extend({ email }).refine(hasLocationAccess, {
  message: "En az bir şube seçin.",
});
export const membershipSchema = membershipFieldsSchema.refine(hasLocationAccess, {
  message: "En az bir şube seçin.",
});
export const businessSchema = z.object({ name: requiredText("İşletme adı", 200), slug });
export const locationSchema = z.object({
  businessId: z.string().uuid("İşletme seçin."),
  name: requiredText("Şube adı", 200),
  googlePlaceId: z
    .string()
    .trim()
    .max(300, "Google Place ID en fazla 300 karakter olabilir.")
    .nullable(),
  whatsappNumber: z
    .string()
    .trim()
    .regex(/^\+?[0-9 ()-]{7,30}$/, "Geçerli bir WhatsApp numarası girin.")
    .nullable(),
});
export const touchpointSchema = z.object({
  locationId: z.string().uuid("Şube seçin."),
  name: requiredText("Masa adı", 150),
  code: z
    .string()
    .trim()
    .min(1, "Masa kodu zorunludur.")
    .max(50, "Masa kodu en fazla 50 karakter olabilir.")
    .regex(/^[A-Za-z0-9_-]+$/, "Masa kodunda harf, rakam, tire ve alt çizgi kullanın."),
  type: z.literal("Table"),
});
export const qrCreateSchema = z.object({
  touchpointId: z.string().uuid("Masa seçin."),
  expiresAtUtc: z.null(),
});
export const feedbackSchema = z
  .object({
    rating: z
      .number({ error: "Puan seçin." })
      .int("Puan tam sayı olmalıdır.")
      .min(1, "Puan en az 1 olmalıdır.")
      .max(5, "Puan en fazla 5 olmalıdır."),
    message: z.string().trim().max(1000, "Yorum en fazla 1000 karakter olabilir.").nullable(),
    categories: z
      .array(z.enum(["Service", "FoodQuality", "Cleanliness", "Speed", "Price", "Staff", "Other"]))
      .max(7, "En fazla 7 konu seçebilirsiniz."),
    contactEmail: z.union([email, z.literal(""), z.null()]),
    contactPhone: z.union([
      z
        .string()
        .trim()
        .regex(/^\+?[0-9 ()-]{7,30}$/, "Geçerli bir telefon numarası girin."),
      z.literal(""),
      z.null(),
    ]),
    contactConsent: z.boolean(),
  })
  .refine((x) => (!x.contactEmail && !x.contactPhone) || x.contactConsent, {
    message: "İletişim bilgisi paylaşıyorsanız iletişim izni vermelisiniz.",
  });

export function validate<T>(schema: z.ZodType<T>, value: unknown): T {
  const result = schema.safeParse(value);
  if (result.success) return result.data;
  throw new Error(result.error.issues[0]?.message ?? "Lütfen form alanlarını kontrol edin.");
}

export function isValid<T>(schema: z.ZodType<T>, value: unknown): boolean {
  return schema.safeParse(value).success;
}
