import { createFileRoute } from "@tanstack/react-router";
import { LegalPage, Section } from "@/components/legal-page";
export const Route = createFileRoute("/cookies")({ component: Cookies });
function Cookies() {
  return (
    <LegalPage title="Çerez Politikası">
      <Section title="Zorunlu çerezler">
        <p>
          Oturum güvenliği ve CSRF koruması için HttpOnly güvenlik çerezleri kullanılır. Bunlar
          giriş ve güvenli işlem için zorunludur; reklam veya davranışsal profil amacı taşımaz.
        </p>
      </Section>
      <Section title="Tarayıcı depolaması">
        <p>
          QR akışında Google bağlantısı tıklamasını aynı oturumla ilişkilendirmek için kısa ömürlü
          sessionStorage kullanılabilir. Tekrarlı ve kötüye kullanılan değerlendirmeleri azaltmak
          için tarayıcıda rastgele oluşturulan anonim bir cihaz kimliği localStorage içinde
          saklanır. Bu değer ad, telefon veya reklam kimliği içermez.
        </p>
      </Section>
      <Section title="Tercihler">
        <p>
          Şu an zorunlu olmayan analitik veya reklam çerezi kullanılmadığından ayrıca rıza bannerı
          gösterilmez. Böyle bir teknoloji eklenirse önceden tercih yönetimi ve açık rıza
          mekanizması sunulmalıdır.
        </p>
      </Section>
    </LegalPage>
  );
}
