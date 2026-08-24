import { createFileRoute } from "@tanstack/react-router";
import { LegalPage, Section } from "@/components/legal-page";
export const Route = createFileRoute("/privacy")({ component: Privacy });
function Privacy() {
  return (
    <LegalPage title="Gizlilik Politikası">
      <Section title="Veri minimizasyonu">
        <p>
          Puan vermek için ad, hesap veya iletişim bilgisi zorunlu değildir. İletişim alanları
          isteğe bağlıdır ve açık izin olmadan kaydedilmez.
        </p>
      </Section>
      <Section title="Saklama">
        <p>
          Kişisel geri bildirim içeriği varsayılan olarak en fazla 365 gün saklanır ve süre sonunda
          otomatik anonimleştirilir. İşletme hukuki gerekliliklere göre daha kısa bir süre
          belirlemelidir. Kötüye kullanımı önlemek için hashlenmiş cihaz ve IP sinyalleri en fazla
          30 gün saklanır. Anonim istatistikler daha uzun süre tutulabilir.
        </p>
      </Section>
      <Section title="Güvenlik">
        <p>
          Tenant ayrımı, yetkilendirme, şifreli aktarım, hashlenmiş QR tokenları, audit kayıtları,
          yedekleme ve erişim kontrolleri uygulanır. Hiçbir sistem mutlak güvenlik garantisi vermez.
        </p>
      </Section>
      <Section title="Üçüncü taraflar">
        <p>
          Google veya WhatsApp bağlantısına geçmek isteğe bağlıdır. Bu hizmetlere geçildiğinde
          ilgili sağlayıcının gizlilik koşulları uygulanır ve yurt dışına veri aktarımı söz konusu
          olabilir.
        </p>
      </Section>
    </LegalPage>
  );
}
