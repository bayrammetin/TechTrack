-- =============================================================================
-- TechTrack - Cihaz Bilgi ve Arıza Kayıt Sistemi
-- 05_performance_tests.sql
-- İndeks Öncesi vs. İndeks Sonrası EXPLAIN ANALYZE Performans Karşılaştırması
-- Not: Tüm test verisi BEGIN ... ROLLBACK bloğu içinde çalıştırılır; böylece
--      canlı sunum veritabanı kirletilmeden gerçekçi binlerce kayıtla ölçüm yapılır.
-- =============================================================================

BEGIN;

\echo '========================================================================='
\echo '1. TEST VERİSİ ÜRETİLİYOR (2.000 Cihaz, 25.000 Arıza Kaydı, 50.000 Tamir Logu)'
\echo '========================================================================='

-- 2.000 adet sentetik cihaz ekle
INSERT INTO devices (customer_id, category_id, brand, model, serial_number, purchase_date, warranty_end_date)
SELECT
    ((g % 5) + 1)                                          AS customer_id,
    ((g % 6) + 1)                                          AS category_id,
    (ARRAY['Dell','HP','Lenovo','Asus','Apple','Cisco'])[1 + (g % 6)],
    'PerfModel-' || g,
    'PERF-SN-' || LPAD(g::TEXT, 6, '0'),
    CURRENT_DATE - ((g % 1000) || ' days')::INTERVAL,
    (CURRENT_DATE - ((g % 1000) || ' days')::INTERVAL) + INTERVAL '730 days'
FROM generate_series(1, 2000) AS g;

-- 25.000 adet sentetik arıza kaydı ekle (çoğunluğu TAMAMLANDI, %4'ü ACIK)
INSERT INTO fault_tickets (device_id, technician_id, title, description, status, priority, created_at, closed_at)
SELECT
    (SELECT id FROM devices WHERE serial_number = 'PERF-SN-' || LPAD(((g % 2000) + 1)::TEXT, 6, '0')),
    ((g % 4) + 1),
    'Performans Test Arızası #' || g,
    'Otomatik generate_series performans analizi için oluşturulmuş arıza açıklaması.',
    CASE
        WHEN g % 25 = 0 THEN 'ACIK'
        WHEN g % 25 = 1 THEN 'INCELENIYOR'
        WHEN g % 25 = 2 THEN 'PARCA_BEKLIYOR'
        ELSE 'TAMAMLANDI'
    END,
    ((g % 5) + 1),
    CURRENT_TIMESTAMP - ((g % 730) || ' days')::INTERVAL - ((g % 1440) || ' minutes')::INTERVAL,
    CASE
        WHEN g % 25 >= 3 THEN (CURRENT_TIMESTAMP - ((g % 730) || ' days')::INTERVAL - ((g % 1440) || ' minutes')::INTERVAL) + INTERVAL '2 days'
        ELSE NULL
    END
FROM generate_series(1, 25000) AS g;

-- 50.000 adet sentetik tamir logu ekle
INSERT INTO repair_logs (ticket_id, technician_id, action_taken, part_used, cost, logged_at)
SELECT
    t.id,
    ((s % 4) + 1),
    'Performans testi müdahale adımı #' || s,
    CASE WHEN s = 2 THEN 'Yedek Parça #' || (t.id % 50) ELSE NULL END,
    (t.id % 500) * 2.50,
    t.created_at + (s || ' hours')::INTERVAL
FROM (SELECT id, created_at FROM fault_tickets WHERE title LIKE 'Performans Test Arızası%' LIMIT 25000) t
CROSS JOIN generate_series(1, 2) AS s;

-- =============================================================================
-- BÖLÜM A: İNDEKS ÖNCESİ ÖLÇÜM (Seq Scan gözlemi)
-- =============================================================================
\echo ''
\echo '========================================================================='
\echo '2. İNDEKSLER GEÇİCİ OLARAK KALDIRILIYOR -> İNDEKS ÖNCESİ EXPLAIN ANALYZE'
\echo '========================================================================='

DROP INDEX IF EXISTS idx_devices_serial;
DROP INDEX IF EXISTS idx_tickets_status_created;
DROP INDEX IF EXISTS idx_tickets_device_id;
DROP INDEX IF EXISTS idx_repair_logs_ticket_id;

ANALYZE devices;
ANALYZE fault_tickets;
ANALYZE repair_logs;

\echo '--- [ÖNCE - SORGU 1] Açık arızaların tarihe göre sıralı ilk 20 kaydı (fault_tickets) ---'
EXPLAIN ANALYZE
SELECT id, device_id, title, status, priority, created_at
FROM fault_tickets
WHERE status = 'ACIK'
ORDER BY created_at DESC
LIMIT 20;

\echo '--- [ÖNCE - SORGU 2] Belirli bir cihaza ait arızalar ve tamir log maliyet toplamı ---'
EXPLAIN ANALYZE
SELECT t.id, t.title, COUNT(rl.id) AS log_count, COALESCE(SUM(rl.cost), 0) AS total_cost
FROM fault_tickets t
LEFT JOIN repair_logs rl ON rl.ticket_id = t.id
WHERE t.device_id = (SELECT id FROM devices WHERE serial_number = 'PERF-SN-001000')
GROUP BY t.id, t.title;

\echo '--- [ÖNCE - SORGU 3] Seri numarası önek araması (LIKE PERF-SN-0012%) ---'
EXPLAIN ANALYZE
SELECT id, brand, model, serial_number
FROM devices
WHERE serial_number LIKE 'PERF-SN-0012%';

-- =============================================================================
-- BÖLÜM B: İNDEKS SONRASI ÖLÇÜM (Index Scan / Bitmap Index Scan gözlemi)
-- =============================================================================
\echo ''
\echo '========================================================================='
\echo '3. İNDEKSLER YENİDEN OLUŞTURULUYOR -> İNDEKS SONRASI EXPLAIN ANALYZE'
\echo '========================================================================='

CREATE INDEX idx_devices_serial          ON devices (serial_number varchar_pattern_ops);
CREATE INDEX idx_tickets_status_created  ON fault_tickets (status, created_at DESC);
CREATE INDEX idx_tickets_device_id       ON fault_tickets (device_id);
CREATE INDEX idx_repair_logs_ticket_id   ON repair_logs (ticket_id);

ANALYZE devices;
ANALYZE fault_tickets;
ANALYZE repair_logs;

\echo '--- [SONRA - SORGU 1] Açık arızaların tarihe göre sıralı ilk 20 kaydı (idx_tickets_status_created) ---'
EXPLAIN ANALYZE
SELECT id, device_id, title, status, priority, created_at
FROM fault_tickets
WHERE status = 'ACIK'
ORDER BY created_at DESC
LIMIT 20;

\echo '--- [SONRA - SORGU 2] Belirli bir cihaza ait arızalar ve tamir log maliyet toplamı (idx_tickets_device_id + idx_repair_logs_ticket_id) ---'
EXPLAIN ANALYZE
SELECT t.id, t.title, COUNT(rl.id) AS log_count, COALESCE(SUM(rl.cost), 0) AS total_cost
FROM fault_tickets t
LEFT JOIN repair_logs rl ON rl.ticket_id = t.id
WHERE t.device_id = (SELECT id FROM devices WHERE serial_number = 'PERF-SN-001000')
GROUP BY t.id, t.title;

\echo '--- [SONRA - SORGU 3] Seri numarası önek araması (idx_devices_serial) ---'
EXPLAIN ANALYZE
SELECT id, brand, model, serial_number
FROM devices
WHERE serial_number LIKE 'PERF-SN-0012%';

-- Test verilerini geri al (canlı seed verileri temiz kalır)
ROLLBACK;

-- PostgreSQL sequence'ları rollback edilmediği için mevcut kayıtlarla hizala
SELECT setval('devices_id_seq',       COALESCE((SELECT MAX(id) FROM devices), 1));
SELECT setval('fault_tickets_id_seq', COALESCE((SELECT MAX(id) FROM fault_tickets), 1));
SELECT setval('repair_logs_id_seq',   COALESCE((SELECT MAX(id) FROM repair_logs), 1));

\echo ''
\echo 'Performans testleri tamamlandı, geçici test verileri ROLLBACK ile temizlendi ve sequence değerleri hizalandı.'
