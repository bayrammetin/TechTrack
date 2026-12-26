-- =============================================================================
-- TechTrack - 06_yetki_gosterimi.sql
-- Sunumda yetkilendirme ve maskelemeyi doğrudan veritabanında gösterme sorguları.
-- pgAdmin: blokları TEK TEK seçip F5 ile çalıştırın. Veri değiştirmez.
-- "permission denied" veren sorgular beklenen sonuçtur.
-- =============================================================================
SET client_encoding = 'UTF8';

-- 1) Roller
SELECT rolname, rolcanlogin
FROM pg_roles
WHERE rolname IN ('role_admin', 'role_technician', 'role_support')
ORDER BY rolname;

-- 2) Hangi rol hangi tabloda / view'de ne yapabiliyor?
SELECT r.rol,
       t.nesne,
       has_table_privilege(r.rol, t.nesne, 'SELECT') AS okuma,
       has_table_privilege(r.rol, t.nesne, 'INSERT') AS ekleme,
       has_table_privilege(r.rol, t.nesne, 'UPDATE') AS guncelleme,
       has_table_privilege(r.rol, t.nesne, 'DELETE') AS silme
FROM (VALUES ('role_admin'), ('role_technician'), ('role_support')) AS r(rol)
CROSS JOIN (VALUES ('customers'), ('devices'), ('fault_tickets'), ('repair_logs'),
                   ('payments'), ('vw_masked_customer_tickets'), ('vw_monthly_revenue')) AS t(nesne)
ORDER BY r.rol, t.nesne;

-- 3) Hangi rol hangi stored procedure'ü çalıştırabiliyor?
SELECT r.rol,
       has_function_privilege(r.rol, 'sp_create_fault_ticket(int,int,varchar,text,int,int)', 'EXECUTE') AS ariza_acabilir,
       has_function_privilege(r.rol, 'sp_complete_ticket(int,int)', 'EXECUTE')                          AS ariza_tamamlayabilir
FROM (VALUES ('role_admin'), ('role_technician'), ('role_support')) AS r(rol);

-- 4) ADMIN: müşteri bilgisi maskesiz
SET ROLE role_admin;
SELECT full_name, email, phone FROM customers ORDER BY id;

-- 5) TEKNİSYEN: customers tablosunu okuyamaz (permission denied)
SET ROLE role_technician;
SELECT full_name, email, phone FROM customers;

-- 6) TEKNİSYEN: aynı bilgiyi yalnızca maskeli view üzerinden görür
SET ROLE role_technician;
SELECT ticket_id, customer_name, masked_email, masked_phone FROM vw_masked_customer_tickets ORDER BY ticket_id;

-- 7) TEKNİSYEN: arıza kaydı silemez (permission denied)
SET ROLE role_technician;
DELETE FROM fault_tickets WHERE id = 1;

-- 8) DESTEK: arıza tamamlayamaz (permission denied)
SET ROLE role_support;
CALL sp_complete_ticket(1, 1);

-- 9) DESTEK: cihaz silemez (permission denied)
SET ROLE role_support;
DELETE FROM devices WHERE id = 1;

-- 10) Kendi kullanıcınıza geri dönün
RESET ROLE;

-- 11) Maskeleme fonksiyonu tek başına
SELECT fn_mask_contact('05321234567')               AS maskeli_telefon,
       fn_mask_contact('ahmet.yilmaz@kurum.com.tr') AS maskeli_eposta;

-- 12) Ekleme / güncelleme / silmeyi canlı göstermek için:
--     siteden işlem yapın, ardından bu sorguyu tekrar çalıştırın.
SELECT id, brand, model, serial_number, customer_id
FROM devices
ORDER BY id DESC;
