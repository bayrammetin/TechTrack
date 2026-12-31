-- =============================================================================
-- TechTrack - Cihaz Bilgi ve Arıza Kayıt Sistemi
-- 03_views_procedures_functions.sql
-- 2 UDF (Fonksiyon), 5 View ve 2 Stored Procedure
-- =============================================================================

-- =============================================================================
-- BÖLÜM 1: KULLANICI TANIMLI FONKSİYONLAR (2 UDF)
-- =============================================================================

-- 1. fn_mask_contact: Telefon (0532***4567) ve E-posta (a***@domain.com) maskeleme
CREATE OR REPLACE FUNCTION fn_mask_contact(input_text TEXT)
RETURNS TEXT
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    v_trimmed   TEXT;
    v_at_pos    INT;
    v_digits    TEXT;
    v_len       INT;
BEGIN
    IF input_text IS NULL OR BTRIM(input_text) = '' THEN
        RETURN '***';
    END IF;

    v_trimmed := BTRIM(input_text);
    v_at_pos  := POSITION('@' IN v_trimmed);

    -- E-posta maskeleme: a***@domain.com
    IF v_at_pos > 1 THEN
        RETURN SUBSTRING(v_trimmed FROM 1 FOR 1) || '***' || SUBSTRING(v_trimmed FROM v_at_pos);
    END IF;

    -- Telefon maskeleme: 0532***4567
    v_digits := REGEXP_REPLACE(v_trimmed, '[^0-9+]', '', 'g');
    v_len    := CHAR_LENGTH(v_digits);

    IF v_len >= 8 THEN
        RETURN SUBSTRING(v_digits FROM 1 FOR 4) || '***' || SUBSTRING(v_digits FROM v_len - 3 FOR 4);
    ELSIF v_len >= 4 THEN
        RETURN SUBSTRING(v_digits FROM 1 FOR 2) || '***' || SUBSTRING(v_digits FROM v_len - 1 FOR 2);
    ELSE
        RETURN '***';
    END IF;
END;
$$;

-- 2. fn_is_under_warranty: Cihazın garanti durumunu hesaplar
CREATE OR REPLACE FUNCTION fn_is_under_warranty(p_device_id INT)
RETURNS BOOLEAN
LANGUAGE plpgsql
STABLE
SECURITY DEFINER
SET search_path = public, pg_temp
AS $$
DECLARE
    v_warranty_end DATE;
BEGIN
    SELECT warranty_end_date
      INTO v_warranty_end
      FROM devices
     WHERE id = p_device_id;

    IF v_warranty_end IS NULL THEN
        RETURN FALSE;
    END IF;

    RETURN v_warranty_end >= CURRENT_DATE;
END;
$$;

-- =============================================================================
-- BÖLÜM 2: 5 ADET VIEW
-- =============================================================================

-- 1. vw_active_tickets: Açık / devam eden arızaları cihaz, kategori ve teknisyenle listeler
CREATE OR REPLACE VIEW vw_active_tickets AS
SELECT
    t.id                                       AS ticket_id,
    t.title,
    t.description,
    t.status,
    t.priority,
    t.created_at,
    d.id                                       AS device_id,
    d.brand || ' ' || d.model                  AS device_name,
    d.serial_number,
    dc.name                                    AS category_name,
    fn_is_under_warranty(d.id)                 AS is_under_warranty,
    c.full_name                                AS customer_name,
    COALESCE(tech.full_name, 'Atanmadı')       AS technician_name,
    COALESCE(tech.specialty, '-')              AS technician_specialty
FROM fault_tickets t
JOIN devices d            ON d.id = t.device_id
JOIN device_categories dc ON dc.id = d.category_id
JOIN customers c          ON c.id = d.customer_id
LEFT JOIN technicians tech ON tech.id = t.technician_id
WHERE t.status IN ('ACIK', 'INCELENIYOR', 'PARCA_BEKLIYOR')
ORDER BY t.priority DESC, t.created_at DESC;

-- 2. vw_technician_workload: Teknisyen bazında açık, devam eden, tamamlanan ve toplam iş sayıları
CREATE OR REPLACE VIEW vw_technician_workload AS
SELECT
    tech.id                                                                            AS technician_id,
    tech.full_name                                                                     AS technician_name,
    tech.specialty,
    tech.is_active,
    COUNT(t.id) FILTER (WHERE t.status IN ('ACIK', 'INCELENIYOR', 'PARCA_BEKLIYOR'))   AS active_tickets,
    COUNT(t.id) FILTER (WHERE t.status = 'TAMAMLANDI')                                 AS completed_tickets,
    COUNT(t.id) FILTER (WHERE t.status = 'IPTAL')                                      AS cancelled_tickets,
    COUNT(t.id)                                                                        AS total_tickets
FROM technicians tech
LEFT JOIN fault_tickets t ON t.technician_id = tech.id
GROUP BY tech.id, tech.full_name, tech.specialty, tech.is_active
ORDER BY active_tickets DESC, total_tickets DESC;

-- 3. vw_device_fault_history: Cihaz bazında toplam arıza sayısı, son arıza tarihi ve toplam tamir maliyeti
CREATE OR REPLACE VIEW vw_device_fault_history AS
SELECT
    d.id                                       AS device_id,
    d.brand || ' ' || d.model                  AS device_name,
    d.serial_number,
    dc.name                                    AS category_name,
    c.full_name                                AS customer_name,
    fn_is_under_warranty(d.id)                 AS is_under_warranty,
    COUNT(DISTINCT t.id)                       AS total_faults,
    MAX(t.created_at)                          AS last_fault_date,
    COALESCE(SUM(rl.cost), 0.00)               AS total_repair_cost
FROM devices d
JOIN device_categories dc  ON dc.id = d.category_id
JOIN customers c           ON c.id = d.customer_id
LEFT JOIN fault_tickets t  ON t.device_id = d.id
LEFT JOIN repair_logs rl   ON rl.ticket_id = t.id
GROUP BY d.id, d.brand, d.model, d.serial_number, dc.name, c.full_name
ORDER BY total_faults DESC, total_repair_cost DESC;

-- 4. vw_monthly_revenue: Aylık tamamlanan arıza sayısı ve fatura/gelir özeti
CREATE OR REPLACE VIEW vw_monthly_revenue AS
SELECT
    TO_CHAR(COALESCE(p.paid_at, t.closed_at, t.created_at), 'YYYY-MM')                   AS revenue_month,
    COUNT(DISTINCT t.id)                                                                  AS completed_tickets,
    COUNT(p.id) FILTER (WHERE p.payment_status = 'GARANTI_KAPSAMINDA')                    AS warranty_covered_count,
    COALESCE(SUM(p.total_amount), 0.00)                                                   AS total_billed_amount,
    COALESCE(SUM(p.total_amount) FILTER (WHERE p.payment_status = 'ODENDI'), 0.00)        AS collected_revenue,
    COALESCE(SUM(p.total_amount) FILTER (WHERE p.payment_status = 'BEKLIYOR'), 0.00)      AS pending_revenue
FROM fault_tickets t
LEFT JOIN payments p ON p.ticket_id = t.id
WHERE t.status = 'TAMAMLANDI'
GROUP BY TO_CHAR(COALESCE(p.paid_at, t.closed_at, t.created_at), 'YYYY-MM')
ORDER BY revenue_month DESC;

-- 5. vw_masked_customer_tickets: Müşteri telefon ve e-postalarını fn_mask_contact ile maskeleyen arıza listesi
CREATE OR REPLACE VIEW vw_masked_customer_tickets AS
SELECT
    t.id                                       AS ticket_id,
    t.title,
    t.status,
    t.priority,
    t.created_at,
    t.closed_at,
    d.brand || ' ' || d.model                  AS device_name,
    d.serial_number,
    c.full_name                                AS customer_name,
    fn_mask_contact(c.email)                   AS masked_email,
    fn_mask_contact(c.phone)                   AS masked_phone,
    COALESCE(tech.full_name, 'Atanmadı')       AS technician_name,
    fn_is_under_warranty(d.id)                 AS is_under_warranty
FROM fault_tickets t
JOIN devices d             ON d.id = t.device_id
JOIN customers c           ON c.id = d.customer_id
LEFT JOIN technicians tech ON tech.id = t.technician_id
ORDER BY t.created_at DESC;

-- =============================================================================
-- BÖLÜM 3: 2 ADET STORED PROCEDURE (CREATE PROCEDURE)
-- =============================================================================

-- 1. sp_create_fault_ticket:
--    Cihazın hâlihazırda açık bir arıza kaydı yoksa tek transaction içinde
--    yeni arıza kaydı ve ilk tamir logunu oluşturur; varsa RAISE EXCEPTION fırlatır.
CREATE OR REPLACE PROCEDURE sp_create_fault_ticket(
    p_device_id       INT,
    p_technician_id   INT,
    p_title           VARCHAR(150),
    p_description     TEXT,
    p_priority        INT DEFAULT 3,
    INOUT p_ticket_id INT DEFAULT NULL
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public, pg_temp
AS $$
DECLARE
    v_device_exists     BOOLEAN;
    v_open_ticket_count INT;
BEGIN
    -- Cihaz varlık kontrolü
    SELECT EXISTS(SELECT 1 FROM devices WHERE id = p_device_id)
      INTO v_device_exists;

    IF NOT v_device_exists THEN
        RAISE EXCEPTION 'Belirtilen cihaz (ID: %) veritabanında bulunamadı!', p_device_id
            USING ERRCODE = 'P0002';
    END IF;

    -- Aynı cihaz için açık/devam eden arıza kaydı kontrolü
    SELECT COUNT(*)
      INTO v_open_ticket_count
      FROM fault_tickets
     WHERE device_id = p_device_id
       AND status IN ('ACIK', 'INCELENIYOR', 'PARCA_BEKLIYOR');

    IF v_open_ticket_count > 0 THEN
        RAISE EXCEPTION 'Bu cihaz (ID: %) için hâlihazırda açık/devam eden bir arıza kaydı bulunmaktadır. Yeni kayıt açılamaz!', p_device_id
            USING ERRCODE = 'P0001';
    END IF;

    -- Yeni arıza kaydını ekle
    INSERT INTO fault_tickets (device_id, technician_id, title, description, status, priority, created_at)
    VALUES (p_device_id, p_technician_id, p_title, p_description, 'ACIK', p_priority, CURRENT_TIMESTAMP)
    RETURNING id INTO p_ticket_id;

    -- İlk tamir logunu aynı transaction içinde ekle
    INSERT INTO repair_logs (ticket_id, technician_id, action_taken, part_used, cost, logged_at)
    VALUES (p_ticket_id, p_technician_id, 'Arıza kaydı oluşturuldu', NULL, 0.00, CURRENT_TIMESTAMP);
END;
$$;

-- 2. sp_complete_ticket:
--    Arızayı TAMAMLANDI yapar, closed_at yazar, repair_logs maliyetlerini toplar,
--    garanti kapsamındaysa 0 TL uygular ve payments tablosuna fatura ekler.
CREATE OR REPLACE PROCEDURE sp_complete_ticket(
    p_ticket_id       INT,
    p_technician_id   INT DEFAULT NULL
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = public, pg_temp
AS $$
DECLARE
    v_device_id       INT;
    v_current_status  VARCHAR(20);
    v_assigned_tech   INT;
    v_total_cost      NUMERIC(10, 2);
    v_under_warranty  BOOLEAN;
    v_final_amount    NUMERIC(10, 2);
    v_payment_status  VARCHAR(25);
    v_paid_at         TIMESTAMP;
BEGIN
    SELECT device_id, status, technician_id
      INTO v_device_id, v_current_status, v_assigned_tech
      FROM fault_tickets
     WHERE id = p_ticket_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Arıza kaydı (ID: %) bulunamadı!', p_ticket_id
            USING ERRCODE = 'P0002';
    END IF;

    IF v_current_status = 'TAMAMLANDI' THEN
        RAISE EXCEPTION 'Arıza kaydı #% zaten TAMAMLANDI durumundadır!', p_ticket_id
            USING ERRCODE = 'P0001';
    END IF;

    IF v_current_status = 'IPTAL' THEN
        RAISE EXCEPTION 'İptal edilmiş arıza kaydı (#%) tamamlanamaz!', p_ticket_id
            USING ERRCODE = 'P0001';
    END IF;

    -- Arıza durumunu ve kapanış zamanını güncelle
    UPDATE fault_tickets
       SET status        = 'TAMAMLANDI',
           closed_at     = CURRENT_TIMESTAMP,
           technician_id = COALESCE(p_technician_id, technician_id)
     WHERE id = p_ticket_id;

    -- Tamir loglarındaki toplam maliyeti hesapla
    SELECT COALESCE(SUM(cost), 0.00)
      INTO v_total_cost
      FROM repair_logs
     WHERE ticket_id = p_ticket_id;

    -- Garanti kontrolü (fn_is_under_warranty UDF çağrısı)
    v_under_warranty := fn_is_under_warranty(v_device_id);

    IF v_under_warranty THEN
        v_final_amount   := 0.00;
        v_payment_status := 'GARANTI_KAPSAMINDA';
        v_paid_at        := CURRENT_TIMESTAMP;
    ELSE
        v_final_amount   := v_total_cost;
        v_payment_status := 'BEKLIYOR';
        v_paid_at        := NULL;
    END IF;

    -- Tamamlanma logunu ekle
    INSERT INTO repair_logs (ticket_id, technician_id, action_taken, part_used, cost, logged_at)
    VALUES (
        p_ticket_id,
        COALESCE(p_technician_id, v_assigned_tech),
        CASE
            WHEN v_under_warranty THEN 'Arıza tamamlandı. Cihaz garanti kapsamında olduğundan fatura 0,00 TL olarak düzenlendi.'
            ELSE 'Arıza tamamlandı. Toplam ' || v_final_amount || ' TL tutarında fatura oluşturuldu.'
        END,
        NULL,
        0.00,
        CURRENT_TIMESTAMP
    );

    -- Fatura / ödeme kaydını oluştur (veya güncelle)
    INSERT INTO payments (ticket_id, total_amount, payment_status, paid_at)
    VALUES (p_ticket_id, v_final_amount, v_payment_status, v_paid_at)
    ON CONFLICT (ticket_id) DO UPDATE
        SET total_amount   = EXCLUDED.total_amount,
            payment_status = EXCLUDED.payment_status,
            paid_at        = EXCLUDED.paid_at;
END;
$$;
