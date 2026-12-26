-- =============================================================================
-- TechTrack - Cihaz Bilgi ve Arıza Kayıt Sistemi
-- 02_seed_data.sql
-- Başlangıç Örnek Verileri (Garantili & Garantisiz Cihazlar, Arızalar, Loglar, Ödemeler)
-- =============================================================================

-- 1. Müşteriler
INSERT INTO customers (full_name, email, phone, address, created_at) VALUES
('Ahmet Yılmaz',   'ahmet.yilmaz@kurum.com.tr',  '05321234567', 'Çankaya, Ankara',       CURRENT_TIMESTAMP - INTERVAL '180 days'),
('Zeynep Demir',   'zeynep.demir@kurum.com.tr',  '05339876543', 'Kadıköy, İstanbul',     CURRENT_TIMESTAMP - INTERVAL '150 days'),
('Mehmet Kaya',    'mehmet.kaya@kurum.com.tr',   '05425551122', 'Bornova, İzmir',        CURRENT_TIMESTAMP - INTERVAL '120 days'),
('Elif Şahin',     'elif.sahin@kurum.com.tr',    '05054443322', 'Nilüfer, Bursa',        CURRENT_TIMESTAMP - INTERVAL '90 days'),
('Can Arslan',     'can.arslan@kurum.com.tr',    '05557778899', 'Muratpaşa, Antalya',    CURRENT_TIMESTAMP - INTERVAL '60 days');

-- 2. Teknisyenler
INSERT INTO technicians (full_name, specialty, email, is_active) VALUES
('Burak Özdemir',  'Dizüstü & Anakart Onarımı',   'burak.ozdemir@techtrack.local',  TRUE),
('Selin Aydın',    'Yazıcı & Çevre Birimleri',    'selin.aydin@techtrack.local',    TRUE),
('Emre Çelik',     'Ağ Cihazları & Sunucu',       'emre.celik@techtrack.local',     TRUE),
('Deniz Koç',      'Mobil Cihaz & Ekran Onarımı', 'deniz.koc@techtrack.local',      TRUE);

-- 3. Cihaz Kategorileri
INSERT INTO device_categories (name, description) VALUES
('Dizüstü Bilgisayar', 'Kurumsal ve bireysel taşınabilir bilgisayarlar'),
('Masaüstü Bilgisayar','İş istasyonları ve ofis bilgisayarları'),
('Yazıcı / Tarayıcı',  'Lazer, mürekkep püskürtmeli yazıcılar ve çok fonksiyonlu cihazlar'),
('Ağ Cihazı',          'Switch, Router, Firewall ve Access Point donanımları'),
('Sunucu',             'Rack ve Tower tipi veri merkezi sunucuları'),
('Tablet / Telefon',   'Kurumsal mobil cihazlar ve tabletler');

-- 4. Cihazlar (Bazıları garanti kapsamında, bazıları garanti süresi dolmuş)
INSERT INTO devices (customer_id, category_id, brand, model, serial_number, purchase_date, warranty_end_date) VALUES
(1, 1, 'Dell',    'Latitude 5540',         'DL5540-A1B2C3', CURRENT_DATE - INTERVAL '200 days', CURRENT_DATE + INTERVAL '530 days'), -- Garanti Kapsamında
(2, 3, 'HP',      'LaserJet Pro M404dn',   'HP-LJ-X9Y8Z7',  CURRENT_DATE - INTERVAL '950 days', CURRENT_DATE - INTERVAL '220 days'), -- Garanti Dışı
(3, 2, 'Lenovo',  'ThinkCentre M70q',      'LN-TC-D4E5F6',  CURRENT_DATE - INTERVAL '300 days', CURRENT_DATE + INTERVAL '430 days'), -- Garanti Kapsamında
(5, 4, 'Cisco',   'Catalyst 2960-X',       'CS-2960-G1H2I3',CURRENT_DATE - INTERVAL '1100 days',CURRENT_DATE - INTERVAL '370 days'), -- Garanti Dışı
(4, 1, 'Apple',   'MacBook Pro 14 M3',     'AP-MBP-998877', CURRENT_DATE - INTERVAL '120 days', CURRENT_DATE + INTERVAL '610 days'), -- Garanti Kapsamında
(1, 5, 'HPE',     'ProLiant DL380 Gen10',  'HPE-DL380-4455',CURRENT_DATE - INTERVAL '800 days', CURRENT_DATE - INTERVAL '70 days');  -- Garanti Dışı

-- 5. Arıza Kayıtları (Açık, İnceleniyor, Parça Bekliyor ve Tamamlandı)
INSERT INTO fault_tickets (device_id, technician_id, title, description, status, priority, created_at, closed_at) VALUES
(1, 1, 'Ekran titremesi ve kararma sorunu',
       'Dizüstü bilgisayar ekranı belirli aralıklarla titreyerek kararıyor. Harici monitörde sorun yok.',
       'INCELENIYOR', 4, CURRENT_TIMESTAMP - INTERVAL '5 days', NULL),

(2, 2, 'Sürekli kağıt sıkışması',
       'Yazıcı her 10 sayfada bir 2. tepsiden kağıt çekerken sıkıştırıyor.',
       'PARCA_BEKLIYOR', 3, CURRENT_TIMESTAMP - INTERVAL '8 days', NULL),

(4, 3, 'Port 24 bağlantı kesilmesi',
       'Switch üzerindeki 24 numaralı port yüksek yükte bağlantıyı kesiyor.',
       'ACIK', 5, CURRENT_TIMESTAMP - INTERVAL '2 days', NULL),

(3, 1, 'SSD disk okuma hatası ve yavaşlama',
       'Sistem açılışında SMART uyarısı veriyor ve açılış 4 dakikayı geçiyor.',
       'TAMAMLANDI', 3, CURRENT_TIMESTAMP - INTERVAL '40 days', CURRENT_TIMESTAMP - INTERVAL '38 days'),

(6, 3, 'Yedek güç kaynağı (PSU) arızası',
       'Sunucu üzerindeki 2. güç kaynağı kırmızı uyarı LED yakıyor.',
       'TAMAMLANDI', 5, CURRENT_TIMESTAMP - INTERVAL '20 days', CURRENT_TIMESTAMP - INTERVAL '18 days'),

(2, 2, 'Toner fırın ünitesi leke bırakıyor',
       'Çıktıların sağ kenarında siyah şerit şeklinde leke oluşuyor.',
       'TAMAMLANDI', 2, CURRENT_TIMESTAMP - INTERVAL '70 days', CURRENT_TIMESTAMP - INTERVAL '68 days');

-- 6. Tamir Logları
INSERT INTO repair_logs (ticket_id, technician_id, action_taken, part_used, cost, logged_at) VALUES
(1, 1, 'Arıza kaydı oluşturuldu ve cihaz teslim alındı.',        NULL,                         0.00,    CURRENT_TIMESTAMP - INTERVAL '5 days'),
(1, 1, 'Ekran fleks kablosu test edildi, panel kontrol ediliyor.', 'eDP Ekran Kablosu',        650.00,  CURRENT_TIMESTAMP - INTERVAL '3 days'),

(2, 2, 'Arıza kaydı oluşturuldu.',                               NULL,                         0.00,    CURRENT_TIMESTAMP - INTERVAL '8 days'),
(2, 2, 'Kağıt alma pateni aşınmış, yedek parça sipariş edildi.', 'HP Pickup Roller Kit',       1250.00, CURRENT_TIMESTAMP - INTERVAL '6 days'),

(3, 3, 'Arıza kaydı oluşturuldu.',                               NULL,                         0.00,    CURRENT_TIMESTAMP - INTERVAL '2 days'),

(4, 1, 'Arıza kaydı oluşturuldu.',                               NULL,                         0.00,    CURRENT_TIMESTAMP - INTERVAL '40 days'),
(4, 1, '512GB NVMe SSD garanti kapsamında değiştirildi.',        'Samsung 512GB NVMe SSD',     2400.00, CURRENT_TIMESTAMP - INTERVAL '38 days'),

(5, 3, 'Arıza kaydı oluşturuldu.',                               NULL,                         0.00,    CURRENT_TIMESTAMP - INTERVAL '20 days'),
(5, 3, '800W Hot-Plug güç kaynağı yenisi ile değiştirildi.',     'HPE 800W Flex Slot PSU',     6800.00, CURRENT_TIMESTAMP - INTERVAL '19 days'),
(5, 3, 'Yük testi yapıldı ve servis tamamlandı.',                NULL,                         700.00,  CURRENT_TIMESTAMP - INTERVAL '18 days'),

(6, 2, 'Arıza kaydı oluşturuldu.',                               NULL,                         0.00,    CURRENT_TIMESTAMP - INTERVAL '70 days'),
(6, 2, 'Fuser (fırın) ünitesi değiştirildi ve kalibre edildi.',  'HP RM2-5425 Fuser Assembly', 3200.00, CURRENT_TIMESTAMP - INTERVAL '68 days');

-- 7. Ödemeler / Faturalar (Tamamlanmış kayıtlar için)
INSERT INTO payments (ticket_id, total_amount, payment_status, paid_at) VALUES
(4, 0.00,    'GARANTI_KAPSAMINDA', CURRENT_TIMESTAMP - INTERVAL '38 days'),
(5, 7500.00, 'ODENDI',             CURRENT_TIMESTAMP - INTERVAL '17 days'),
(6, 3200.00, 'ODENDI',             CURRENT_TIMESTAMP - INTERVAL '67 days');
