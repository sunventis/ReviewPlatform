import { createFileRoute } from "@tanstack/react-router";
import { LegalPage, Section } from "@/components/legal-page";
export const Route = createFileRoute("/disclosure")({ component: Disclosure });
function Disclosure() {
  return (
    <LegalPage title="KVKK Aydınlatma Metni">
      <Section title="Veri sorumlusu ve veri işleyen">
        <p>
          QR ekranında adı gösterilen işletme, müşteri değerlendirmesi ve isteğe bağlı iletişim
          bilgileri bakımından veri sorumlusudur. NPlatform bu verileri işletmenin talimatıyla
          barındıran veri işleyen konumundadır. Platform hesap ve güvenlik kayıtlarında hizmet
          sağlayıcı ayrıca veri sorumlusu olabilir.
        </p>
      </Section>
      <Section title="İşlenen veriler">
        <p>
          Puan, yorum, kategori, şube ve masa bilgisi; açıkça tercih edilirse e-posta/telefon ve
          iletişim izni; güvenlik ve tekrarlı değerlendirmeleri önlemek için zaman, hashlenmiş IP,
          anonim cihaz kimliği, audit ve teknik işlem kayıtları işlenebilir. Ham cihaz kimliği ve
          ham IP kötüye kullanım kontrolü tablosunda saklanmaz.
        </p>
      </Section>
      <Section title="Amaç ve hukuki sebep">
        <p>
          Hizmet kalitesini ölçmek, geri bildirimleri sonuçlandırmak, güvenliği sağlamak ve hukuki
          yükümlülükleri yerine getirmek amaçlanır. İletişim bilgisi yalnız açık rıza ile alınır;
          temel değerlendirme sözleşmenin kurulması/ifası, meşru menfaat ve ilgili hukuki
          yükümlülüklere dayanabilir.
        </p>
      </Section>
      <Section title="Aktarım ve haklar">
        <p>
          Veriler yetkili işletme personeli, barındırma/e-posta sağlayıcıları ve hukuken yetkili
          mercilerle sınırlı paylaşılabilir. Erişim, düzeltme, silme, anonimleştirme ve itiraz
          talepleri QR ekranında adı gösterilen işletmeye iletilmelidir.
        </p>
      </Section>
    </LegalPage>
  );
}
