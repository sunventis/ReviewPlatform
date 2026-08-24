# KVKK operasyon rehberi (hukuk incelemesi bekleyen taslak)

## Roller

- QR ekranında adı görünen işletme, müşteri puanı, yorum ve iletişim bilgileri bakımından veri sorumlusudur.
- NPlatform, işletmenin talimatıyla barındırma ve yazılım hizmeti sağlayan veri işleyendir.
- NPlatform; platform kullanıcı hesapları, faturalama, güvenlik ve kendi audit kayıtları bakımından ayrıca veri sorumlusu olabilir.

## Veri envanteri ve varsayılan saklama

| Veri | Amaç | Varsayılan süre | Süre sonu |
|---|---|---:|---|
| Puan/kategori | Hizmet kalitesi analizi | 365 gün kişisel bağlam | Anonim istatistik |
| Serbest yorum | Şikâyet çözümü | 365 gün | Silme/anonimleştirme |
| E-posta/telefon | İzinli geri dönüş | 365 gün veya talep sonu | Silme |
| Rıza sürümü | İspat ve uyum | İlgili zamanaşımı | Erişimi kısıtlı arşiv |
| Hesap/audit | Güvenlik ve yetki | Hukuk danışmanının belirleyeceği süre | Silme/anonimleştirme |
| Yedek | Felaket kurtarma | Operasyon politikasındaki süre | Rotasyonla silme |

`DataRetention__FeedbackPersonalDataDays` hukuk danışmanının ve işletmenin kararına göre ayarlanmalıdır.

## İlgili kişi talebi prosedürü

1. Talebi alan işletme kimlik doğrulamasını güvenli ve ölçülü biçimde yapar.
2. Tenant yöneticisi ilgili feedback kaydını anonimleştirir veya veri dışa aktarımını alır.
3. İşlem audit log ile kayıt altına alınır.
4. Yedeklerdeki kopya aktif sisteme geri dönmedikçe kullanılmaz ve normal rotasyonla silinir.
5. Talep sonucu, yasal süre içinde talep sahibine işletme tarafından bildirilir.

## Üretimden önce hukuk kontrolü

- Şirket unvanı, MERSİS/vergi bilgisi, adres ve iletişim kanalı
- Her veri kategorisinin hukuki sebebi
- Yurt dışı aktarım mekanizması ve kullanılan sağlayıcılar
- Saklama/imha süreleri ve periyodik imha takvimi
- Başvuru kanalı ve yanıt prosedürü
- Veri sorumlusu–veri işleyen sözleşmesi
- Google ve WhatsApp yönlendirmelerinin güncel metinleri

Bu belge hukuki görüş değildir; uygulamadaki teknik kontrolleri açıklayan çalışma taslağıdır.
