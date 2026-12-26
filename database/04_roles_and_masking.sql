-- =============================================================================
-- TechTrack - Cihaz Bilgi ve Arıza Kayıt Sistemi
-- 04_roles_and_masking.sql
-- PostgreSQL Rolleri, En Az Yetki (Least Privilege) ve Veri Maskeleme
-- =============================================================================

-- 1. Rolleri güvenli (idempotent) şekilde oluştur
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'role_admin') THEN
        CREATE ROLE role_admin NOLOGIN;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'role_technician') THEN
        CREATE ROLE role_technician NOLOGIN;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'role_support') THEN
        CREATE ROLE role_support NOLOGIN;
    END IF;
END
$$;

-- Uygulama / yönetici kullanıcısının SET LOCAL ROLE ile geçiş yapabilmesi için üyelikler
GRANT role_admin, role_technician, role_support TO CURRENT_USER;

-- =============================================================================
-- 2. ÖNCE PUBLIC VE ROLLERDEN VARSAYILAN YETKİLERİ GERİ AL (LEAST PRIVILEGE)
-- =============================================================================
REVOKE ALL ON ALL TABLES IN SCHEMA public FROM PUBLIC;
REVOKE ALL ON ALL SEQUENCES IN SCHEMA public FROM PUBLIC;
REVOKE ALL ON ALL FUNCTIONS IN SCHEMA public FROM PUBLIC;
REVOKE ALL ON ALL PROCEDURES IN SCHEMA public FROM PUBLIC;

REVOKE ALL ON ALL TABLES IN SCHEMA public FROM role_admin, role_technician, role_support;
REVOKE ALL ON ALL SEQUENCES IN SCHEMA public FROM role_admin, role_technician, role_support;
REVOKE ALL ON ALL FUNCTIONS IN SCHEMA public FROM role_admin, role_technician, role_support;
REVOKE ALL ON ALL PROCEDURES IN SCHEMA public FROM role_admin, role_technician, role_support;

GRANT USAGE ON SCHEMA public TO role_admin, role_technician, role_support;

-- =============================================================================
-- 3. ROLE_ADMIN: Tüm tablo, view, sequence, prosedür ve fonksiyonlarda TAM YETKİ
--    (Müşteri verilerine maskesiz tam erişim)
-- =============================================================================
GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA public TO role_admin;
GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public TO role_admin;
GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA public TO role_admin;
GRANT EXECUTE ON ALL PROCEDURES IN SCHEMA public TO role_admin;

-- =============================================================================
-- 4. ROLE_TECHNICIAN:
--    - fault_tickets ve repair_logs üzerinde okuma / ekleme / güncelleme
--    - devices, device_categories, technicians tablolarında yalnızca okuma
--    - customers tablosuna DOĞRUDAN ERİŞİM YOK! (Sadece vw_masked_customer_tickets üzerinden maskeli erişim)
--    - payments tablosuna doğrudan yazma yok; yalnızca sp_complete_ticket prosedürü ile fatura kesebilir
-- =============================================================================
GRANT SELECT, UPDATE ON TABLE fault_tickets TO role_technician;
GRANT SELECT, INSERT, UPDATE ON TABLE repair_logs TO role_technician;
GRANT USAGE, SELECT ON SEQUENCE repair_logs_id_seq TO role_technician;

GRANT SELECT ON TABLE devices, device_categories, technicians TO role_technician;
GRANT SELECT ON TABLE payments TO role_technician;

-- View erişimleri (müşteri bilgisi sadece maskeli view üzerinden!)
GRANT SELECT ON vw_masked_customer_tickets TO role_technician;
GRANT SELECT ON vw_active_tickets TO role_technician;
GRANT SELECT ON vw_technician_workload TO role_technician;
GRANT SELECT ON vw_device_fault_history TO role_technician;

-- Fonksiyon ve Stored Procedure yetkisi
GRANT EXECUTE ON FUNCTION fn_mask_contact(TEXT) TO role_technician;
GRANT EXECUTE ON FUNCTION fn_is_under_warranty(INT) TO role_technician;
GRANT EXECUTE ON PROCEDURE sp_complete_ticket(INT, INT) TO role_technician;

-- Müşteri tablosuna doğrudan erişimi açıkça yasakla (maskeleme zorunluluğu)
REVOKE ALL ON TABLE customers FROM role_technician;
REVOKE DELETE ON TABLE devices, fault_tickets, repair_logs, payments FROM role_technician;

-- =============================================================================
-- 5. ROLE_SUPPORT:
--    - Cihaz ve müşteri kaydı oluşturma / okuma
--    - Arıza kaydı açma (sp_create_fault_ticket)
--    - Özet view'leri okuma
--    - Arıza tamamlama (sp_complete_ticket) ve kayıt silme YETKİSİ YOK!
-- =============================================================================
GRANT SELECT, INSERT, UPDATE ON TABLE devices TO role_support;
GRANT USAGE, SELECT ON SEQUENCE devices_id_seq TO role_support;

GRANT SELECT, INSERT ON TABLE customers TO role_support;
GRANT USAGE, SELECT ON SEQUENCE customers_id_seq TO role_support;

GRANT SELECT ON TABLE device_categories, technicians, fault_tickets, repair_logs, payments TO role_support;

-- Özet View erişimleri
GRANT SELECT ON vw_active_tickets TO role_support;
GRANT SELECT ON vw_technician_workload TO role_support;
GRANT SELECT ON vw_device_fault_history TO role_support;
GRANT SELECT ON vw_monthly_revenue TO role_support;
GRANT SELECT ON vw_masked_customer_tickets TO role_support;

-- Fonksiyon ve Stored Procedure yetkisi (yalnızca arıza oluşturma)
GRANT EXECUTE ON FUNCTION fn_mask_contact(TEXT) TO role_support;
GRANT EXECUTE ON FUNCTION fn_is_under_warranty(INT) TO role_support;
GRANT EXECUTE ON PROCEDURE sp_create_fault_ticket(INT, INT, VARCHAR, TEXT, INT, INT) TO role_support;

-- Destek rolü arıza tamamlayamaz veya kayıt silemez
REVOKE EXECUTE ON PROCEDURE sp_complete_ticket(INT, INT) FROM role_support;
REVOKE DELETE ON TABLE customers, devices, fault_tickets, repair_logs, payments FROM role_support;
