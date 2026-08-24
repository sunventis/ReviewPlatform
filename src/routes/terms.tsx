import { createFileRoute } from "@tanstack/react-router";
import { LegalPage, Section } from "@/components/legal-page";
export const Route = createFileRoute("/terms")({ component: Terms });
function Terms() {
  return (
    <LegalPage title="Kullanım Koşulları">
      <Section title="Hizmet kapsamı">
        <p>
          NPlatform işletmelerin QR üzerinden geri bildirim toplamasını ve operasyonel olarak
          yönetmesini sağlar. Google ve WhatsApp bağımsız üçüncü taraf hizmetlerdir.
        </p>
      </Section>
      <Section title="Kabul edilebilir kullanım">
        <p>
          Yanıltıcı yönlendirme, sahte değerlendirme, review gating, hukuka aykırı kişisel veri
          toplama, yetkisiz erişim ve hizmeti kötüye kullanma yasaktır.
        </p>
      </Section>
      <Section title="İşletmenin sorumluluğu">
        <p>
          İşletme kendi aydınlatma yükümlülüklerinden, personel yetkilerinden, müşteri taleplerine
          yanıt vermekten ve tanımladığı Google/WhatsApp bilgilerinin doğruluğundan sorumludur.
        </p>
      </Section>
      <Section title="Hizmet sürekliliği">
        <p>
          Bakım, güvenlik veya mücbir sebep durumlarında hizmet geçici kesilebilir. Paket limitleri
          ve abonelik durumu erişimi etkileyebilir.
        </p>
      </Section>
    </LegalPage>
  );
}
