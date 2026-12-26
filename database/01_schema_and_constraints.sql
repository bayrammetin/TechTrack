-- =============================================================================
-- TechTrack - Cihaz Bilgi ve Arıza Kayıt Sistemi
-- 01_schema_and_constraints.sql
-- 3NF (Üçüncü Normal Form) Veritabanı Şeması, Kısıtlar ve Performans İndeksleri
-- =============================================================================

-- Tekrar çalıştırılabilirlik için mevcut nesneleri bağımlılık sırasıyla temizle
DROP TABLE IF EXISTS payments CASCADE;
DROP TABLE IF EXISTS repair_logs CASCADE;
DROP TABLE IF EXISTS fault_tickets CASCADE;
DROP TABLE IF EXISTS devices CASCADE;
DROP TABLE IF EXISTS device_categories CASCADE;
DROP TABLE IF EXISTS technicians CASCADE;
DROP TABLE IF EXISTS customers CASCADE;

-- =============================================================================
-- 1. CUSTOMERS (Müşteriler)
-- =============================================================================
CREATE TABLE customers (
    id          SERIAL PRIMARY KEY,
    full_name   VARCHAR(120) NOT NULL,
    email       VARCHAR(150) NOT NULL,
    phone       VARCHAR(25)  NOT NULL,
    address     TEXT         NOT NULL DEFAULT '',
    created_at  TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT uq_customers_email UNIQUE (email)
);

-- =============================================================================
-- 2. TECHNICIANS (Teknisyenler)
-- =============================================================================
CREATE TABLE technicians (
    id          SERIAL PRIMARY KEY,
    full_name   VARCHAR(120) NOT NULL,
    specialty   VARCHAR(100) NOT NULL,
    email       VARCHAR(150) NOT NULL,
    is_active   BOOLEAN      NOT NULL DEFAULT TRUE,

    CONSTRAINT uq_technicians_email UNIQUE (email)
);

-- =============================================================================
-- 3. DEVICE_CATEGORIES (Cihaz Kategorileri)
-- =============================================================================
CREATE TABLE device_categories (
    id          SERIAL PRIMARY KEY,
    name        VARCHAR(80)  NOT NULL,
    description VARCHAR(255) NOT NULL DEFAULT '',

    CONSTRAINT uq_device_categories_name UNIQUE (name)
);

-- =============================================================================
-- 4. DEVICES (Cihazlar)
-- =============================================================================
CREATE TABLE devices (
    id                SERIAL PRIMARY KEY,
    customer_id       INT          NOT NULL,
    category_id       INT          NOT NULL,
    brand             VARCHAR(80)  NOT NULL,
    model             VARCHAR(100) NOT NULL,
    serial_number     VARCHAR(60)  NOT NULL,
    purchase_date     DATE         NOT NULL DEFAULT CURRENT_DATE,
    warranty_end_date DATE         NULL,

    CONSTRAINT uq_devices_serial UNIQUE (serial_number),
    CONSTRAINT chk_warranty_date CHECK (warranty_end_date IS NULL OR warranty_end_date >= purchase_date),
    CONSTRAINT fk_devices_customer
        FOREIGN KEY (customer_id) REFERENCES customers (id)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_devices_category
        FOREIGN KEY (category_id) REFERENCES device_categories (id)
        ON DELETE RESTRICT ON UPDATE CASCADE
);

-- =============================================================================
-- 5. FAULT_TICKETS (Arıza Kayıtları)
-- =============================================================================
CREATE TABLE fault_tickets (
    id            SERIAL PRIMARY KEY,
    device_id     INT          NOT NULL,
    technician_id INT          NULL,
    title         VARCHAR(150) NOT NULL,
    description   TEXT         NOT NULL,
    status        VARCHAR(20)  NOT NULL DEFAULT 'ACIK',
    priority      INT          NOT NULL DEFAULT 3,
    created_at    TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    closed_at     TIMESTAMP    NULL,

    CONSTRAINT chk_ticket_status
        CHECK (status IN ('ACIK', 'INCELENIYOR', 'PARCA_BEKLIYOR', 'TAMAMLANDI', 'IPTAL')),
    CONSTRAINT chk_ticket_priority
        CHECK (priority BETWEEN 1 AND 5),
    CONSTRAINT chk_ticket_closed_date
        CHECK (closed_at IS NULL OR closed_at >= created_at),
    CONSTRAINT fk_tickets_device
        FOREIGN KEY (device_id) REFERENCES devices (id)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT fk_tickets_technician
        FOREIGN KEY (technician_id) REFERENCES technicians (id)
        ON DELETE SET NULL ON UPDATE CASCADE
);

-- =============================================================================
-- 6. REPAIR_LOGS (Tamir / Müdahale Kayıtları)
-- =============================================================================
CREATE TABLE repair_logs (
    id            SERIAL PRIMARY KEY,
    ticket_id     INT            NOT NULL,
    technician_id INT            NULL,
    action_taken  TEXT           NOT NULL,
    part_used     VARCHAR(120)   NULL,
    cost          NUMERIC(10, 2) NOT NULL DEFAULT 0.00,
    logged_at     TIMESTAMP      NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT chk_repair_cost CHECK (cost >= 0),
    CONSTRAINT fk_repair_logs_ticket
        FOREIGN KEY (ticket_id) REFERENCES fault_tickets (id)
        ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT fk_repair_logs_technician
        FOREIGN KEY (technician_id) REFERENCES technicians (id)
        ON DELETE SET NULL ON UPDATE CASCADE
);

-- =============================================================================
-- 7. PAYMENTS (Ödeme ve Fatura Kayıtları)
-- =============================================================================
CREATE TABLE payments (
    id             SERIAL PRIMARY KEY,
    ticket_id      INT            NOT NULL,
    total_amount   NUMERIC(10, 2) NOT NULL DEFAULT 0.00,
    payment_status VARCHAR(25)    NOT NULL DEFAULT 'BEKLIYOR',
    paid_at        TIMESTAMP      NULL,

    CONSTRAINT uq_payments_ticket UNIQUE (ticket_id),
    CONSTRAINT chk_payment_amount CHECK (total_amount >= 0),
    CONSTRAINT chk_payment_status
        CHECK (payment_status IN ('BEKLIYOR', 'ODENDI', 'GARANTI_KAPSAMINDA', 'IPTAL')),
    CONSTRAINT fk_payments_ticket
        FOREIGN KEY (ticket_id) REFERENCES fault_tickets (id)
        ON DELETE CASCADE ON UPDATE CASCADE
);

-- =============================================================================
-- PERFORMANS İNDEKSLERİ
-- =============================================================================
-- Seri numarasına göre önek (LIKE) ve hızlı arama indeksi
CREATE INDEX idx_devices_serial
    ON devices (serial_number varchar_pattern_ops);

-- Arıza durumu ve oluşturulma tarihine göre birleşik (composite) indeks
CREATE INDEX idx_tickets_status_created
    ON fault_tickets (status, created_at DESC);

-- Cihaza ait arıza geçmişi JOIN / filtreleme indeksi
CREATE INDEX idx_tickets_device_id
    ON fault_tickets (device_id);

-- Arıza kaydına ait tamir logları JOIN / maliyet toplama indeksi
CREATE INDEX idx_repair_logs_ticket_id
    ON repair_logs (ticket_id);
