# TechTrack — Cihaz Bilgi ve Arıza Kayıt Sistemi

**TechTrack**, hem **İleri Web Programlama** (ASP.NET Core 8 MVC + REST API + Bootstrap 5.3) hem de **Veritabanı Yönetim Sistemleri (PostgreSQL 16)** derslerinin tüm değerlendirme kriterlerini tek bir canlı, doğrulanmış ve sunumda kanıtlanabilir uygulamada karşılayan **Cihaz Bilgi ve Arıza Kayıt Sistemidir**.

---

## 1. Hızlı Başlatma

### Seçenek A — Docker Compose ile Tek Komutla Çalıştırma (Önerilen)

Docker yüklü herhangi bir bilgisayarda kök dizinde şu komutu çalıştırmanız yeterlidir:

```bash
docker compose up --build
```

- **PostgreSQL 16** otomatik başlar ve `database/01..04*.sql` dosyalarını sırayla çalıştırarak `techtrack_db` veritabanını, 7 tabloyu, örnek verileri, 5 View'ı, 2 Stored Procedure'ü, 2 UDF'i ve 3 PostgreSQL rolünü hazırlar.
- **Web Uygulaması & REST API:** `http://localhost:5196`

Performans testini (`EXPLAIN ANALYZE` — indeks öncesi vs. indeks sonrası) Docker konteynerinde çalıştırmak için:

```bash
docker exec -i techtrack_postgres psql -U postgres -d techtrack_db < database/05_performance_tests.sql
```

### Seçenek B — Yerel PostgreSQL + .NET SDK ile Çalıştırma

1. PostgreSQL 16 üzerinde `techtrack_db` veritabanını oluşturun (`postgres`/`postgres`) ve scriptleri sırayla çalıştırın:
   ```bash
   psql -h localhost -p 5432 -U postgres -d techtrack_db -f database/01_schema_and_constraints.sql
   psql -h localhost -p 5432 -U postgres -d techtrack_db -f database/02_seed_data.sql
   psql -h localhost -p 5432 -U postgres -d techtrack_db -f database/03_views_procedures_functions.sql
   psql -h localhost -p 5432 -U postgres -d techtrack_db -f database/04_roles_and_masking.sql
   psql -h localhost -p 5432 -U postgres -d techtrack_db -f database/05_performance_tests.sql
   ```
2. Uygulamayı başlatın:
   ```bash
   dotnet run --launch-profile http
   ```
3. Tarayıcıda `http://localhost:5196` adresini açın.

---

## Güvenlik Notu

Bu proje bir **ders / demo uygulamasıdır** ve yalnızca kendi bilgisayarınızda (`localhost`) çalıştırılmak üzere tasarlanmıştır. **İnternete açık bir sunucuya bu haliyle kurmayın:**

- Kullanıcı girişi (authentication) yoktur. Rol, sunumda göstermek için arayüzden veya `X-DB-Role` başlığından serbestçe seçilir ve varsayılan rol yöneticidir.
- Veritabanı parolası (`postgres`/`postgres`) yalnızca yerel geliştirme içindir ve uygulama veritabanına süper kullanıcıyla bağlanır.
- `AllowedHosts` yalnızca `localhost` adreslerini kabul eder.

---

## 2. Veritabanı ER Diyagramı (3NF — 7 Tablo)

```mermaid
erDiagram
    customers {
        SERIAL id PK
        VARCHAR full_name
        VARCHAR email UK
        VARCHAR phone
        TEXT address
        TIMESTAMP created_at
    }

    device_categories {
        SERIAL id PK
        VARCHAR name UK
        VARCHAR description
    }

    technicians {
        SERIAL id PK
        VARCHAR full_name
        VARCHAR specialty
        VARCHAR email UK
        BOOLEAN is_active
    }

    devices {
        SERIAL id PK
        INT customer_id FK
        INT category_id FK
        VARCHAR brand
        VARCHAR model
        VARCHAR serial_number UK
        DATE purchase_date
        DATE warranty_end_date
    }

    fault_tickets {
        SERIAL id PK
        INT device_id FK
        INT technician_id FK
        VARCHAR title
        TEXT description
        VARCHAR status
        INT priority
        TIMESTAMP created_at
        TIMESTAMP closed_at
    }

    repair_logs {
        SERIAL id PK
        INT ticket_id FK
        INT technician_id FK
        TEXT action_taken
        VARCHAR part_used
        NUMERIC cost
        TIMESTAMP logged_at
    }

    payments {
        SERIAL id PK
        INT ticket_id FK, UK
        NUMERIC total_amount
        VARCHAR payment_status
        TIMESTAMP paid_at
    }

    customers ||--o{ devices : "sahiptir (RESTRICT)"
    device_categories ||--o{ devices : "siniflandirir (RESTRICT)"
    devices ||--o{ fault_tickets : "ariza_kaydi (RESTRICT)"
    technicians ||--o{ fault_tickets : "atanir (SET NULL)"
    fault_tickets ||--o{ repair_logs : "mudahale_loglari (CASCADE)"
    technicians ||--o{ repair_logs : "yazar (SET NULL)"
    fault_tickets ||--o| payments : "faturalanir (CASCADE)"
```

---

## 3. İster – Kanıt Eşleştirme Tablosu (Ders Değerlendirme Kriterleri)

| Değerlendirme İsteri | Projede Karşılayan Dosya(lar) | Veritabanı / Uygulama Nesnesi ve Sunum Kanıtı |
|---|---|---|
| **1. 6+ Varlık & 3NF Şema Tasarımı** | `database/01_schema_and_constraints.sql` | 3NF uyumlu **7 tablo**: `customers`, `technicians`, `device_categories`, `devices`, `fault_tickets`, `repair_logs`, `payments` |
| **2. Anahtar & Referans Bütünlüğü (PK, FK, ON DELETE / ON UPDATE)** | `database/01_schema_and_constraints.sql` | Tüm tablolarda `SERIAL PRIMARY KEY`, 7 adet `FOREIGN KEY`; `ON DELETE RESTRICT` (`devices`, `fault_tickets`), `ON DELETE CASCADE` (`repair_logs`, `payments`), `ON DELETE SET NULL` (`technician_id`) |
| **3. En Az 3 Farklı Türde, 5+ İsimli Kısıt** | `database/01_schema_and_constraints.sql` | **UNIQUE:** `uq_devices_serial`, `uq_customers_email`, `uq_technicians_email`, `uq_device_categories_name`, `uq_payments_ticket` <br>**CHECK:** `chk_ticket_status`, `chk_ticket_priority`, `chk_repair_cost`, `chk_payment_amount`, `chk_payment_status`, `chk_warranty_date`, `chk_ticket_closed_date` <br>**NOT NULL & DEFAULT:** Tüm zorunlu kolonlarda |
| **4. Sorgu Performansı İndeksleri & EXPLAIN ANALYZE** | `database/01_schema_and_constraints.sql`<br>`database/05_performance_tests.sql` | **4 İndeks:** `idx_devices_serial`, `idx_tickets_status_created`, `idx_tickets_device_id`, `idx_repair_logs_ticket_id`. `05_performance_tests.sql` 2.000 cihaz, 25.000 arıza ve 50.000 tamir logu üretip indeks öncesi (`Seq Scan`) vs. sonrası (`Index Scan`) `EXPLAIN ANALYZE` sonuçlarını gösterir. |
| **5. 5 Adet View** | `database/03_views_procedures_functions.sql`<br>`Controllers/ReportsController.cs`<br>`Views/Reports/Index.cshtml` | 1. `vw_active_tickets` <br>2. `vw_technician_workload` (`GROUP BY`) <br>3. `vw_device_fault_history` <br>4. `vw_monthly_revenue` <br>5. `vw_masked_customer_tickets` (Arayüzde **Raporlar (5 View)** sekmesinde canlı) |
| **6. 2 Adet Stored Procedure (`CREATE PROCEDURE`)** | `database/03_views_procedures_functions.sql`<br>`Services/PostgresDataService.cs`<br>`Controllers/TicketController.cs` | 1. `sp_create_fault_ticket`: Açık arıza varsa `RAISE EXCEPTION` fırlatır; yoksa tek transaction'da arıza + ilk tamir logunu açar. <br>2. `sp_complete_ticket`: Durumu `TAMAMLANDI` yapar, `closed_at` yazar, `repair_logs` maliyetlerini toplar (garanti kapsamındaysa `0 TL`), `payments` faturasını keser. |
| **7. 2 Adet UDF (`CREATE FUNCTION`)** | `database/03_views_procedures_functions.sql` | 1. `fn_mask_contact(TEXT) RETURNS TEXT`: Telefon (`0532***4567`) ve e-posta (`a***@kurum.com.tr`) maskeleme. <br>2. `fn_is_under_warranty(INT) RETURNS BOOLEAN`: Garanti kontrolü (Cihaz kartlarında canlı rozet). |
| **8. Yetkilendirme (3 Rol) & Veri Maskeleme** | `database/04_roles_and_masking.sql`<br>`Services/RoleContext.cs`<br>`Services/PostgresDataService.cs`<br>`Views/Shared/_Layout.cshtml`<br>`Views/Customer/Index.cshtml` | `role_admin`, `role_technician`, `role_support` rolleri + `GRANT`/`REVOKE` (Least Privilege). Her sorgu `SET LOCAL ROLE` ile çalışır. Üst menüden **Teknisyen** seçildiğinde müşteri iletişim verileri anlık maskelenir ve `customers` tablosu / silme işlemleri PostgreSQL `42501` hatasıyla engellenir. |
| **9. Ön Yüz, CRUD & REST API Entegrasyonu** | `Controllers/*.cs`<br>`Views/**/*.cshtml`<br>`Controllers/ApiController.cs` | Cihaz CRUD + garanti rozeti, Arıza açma (`sp_create_fault_ticket`), tamir logu ekleme, tek tıkla tamamlama (`sp_complete_ticket`), 5 View rapor sekmeleri, Rol Değiştirici ve `/api/*` REST JSON uç noktaları. |
| **10. Klasör Yapısı & Dokümantasyon** | `database/01..05*.sql`<br>`Dockerfile`, `docker-compose.yml`<br>`README.md` | Sıralı SQL dosyaları, Docker Compose orkestrasyonu, Mermaid ER Diyagramı ve İster–Kanıt tablosu. |

---

## 4. Proje Klasör Yapısı

```text
TechTract/
├── database/
│   ├── 01_schema_and_constraints.sql
│   ├── 02_seed_data.sql
│   ├── 03_views_procedures_functions.sql
│   ├── 04_roles_and_masking.sql
│   └── 05_performance_tests.sql
├── Controllers/
│   ├── ApiController.cs        # JSON REST API (/api/*)
│   ├── CustomerController.cs   # Müşteri yönetimi & role_technician yetki engeli testi
│   ├── DeviceController.cs     # Cihaz CRUD + fn_is_under_warranty
│   ├── HomeController.cs       # Dashboard & Rehber
│   ├── ReportsController.cs    # 5 PostgreSQL View Raporları
│   ├── RoleController.cs       # Canlı PostgreSQL rol değiştirici
│   └── TicketController.cs     # Arıza akışı (sp_create_fault_ticket, repair_logs, sp_complete_ticket)
├── Models/
│   ├── PgModels.cs             # 7 varlık, form ve 5 View modelleri
│   ├── StatsSummaryViewModel.cs
│   └── ErrorViewModel.cs
├── Services/
│   ├── IPostgresDataService.cs
│   ├── PostgresDataService.cs  # Npgsql + SET LOCAL ROLE + SP/View/UDF çağrıları
│   └── RoleContext.cs          # Cookie & X-DB-Role başlığından aktif rol çözümleme
├── ViewComponents/
│   └── StatsSummaryViewComponent.cs
├── Views/
├── Dockerfile
├── docker-compose.yml
└── README.md
```

---

## 5. Sunumda Canlı Gösterim Senaryosu

1. **Garanti & Cihaz Ekleme:** **Cihazlar → Yeni Cihaz Ekle** ile yeni cihaz ekleyin (`fn_is_under_warranty` rozetini gösterin). Aynı seri numarasıyla tekrar deneyerek `uq_devices_serial` kısıtını kanıtlayın.
2. **Stored Procedure #1 (`sp_create_fault_ticket`):** Hâlihazırda açık arızası olan bir cihaza yeni arıza açmayı deneyin → PostgreSQL `RAISE EXCEPTION` uyarısını gösterin. Ardından açık arızası olmayan bir cihaza (ör. `Apple MacBook Pro 14 M3`) arıza açın → hem `fault_tickets` hem `repair_logs` kaydının tek transaction'da oluştuğunu gösterin.
3. **Tamir Logu & Stored Procedure #2 (`sp_complete_ticket`):** Arıza detayında tamir logu (ör. 1.500 TL) ekleyin ve **Arızayı Tamamla** butonuna basın → Garantili cihazda faturanın **0,00 TL (`GARANTI_KAPSAMINDA`)**, garanti dışı cihazda toplam maliyet tutarında (`BEKLIYOR`) kesildiğini gösterin.
4. **5 View Raporları:** Üst menüden **Raporlar (5 View)** sayfasında tüm 5 görünümü sekmelerle canlı gösterin.
5. **Canlı Rol Değiştirme & Veri Maskeleme:** Üst sağdaki **Rol Değiştirici**'den **Teknisyen (`role_technician`)** seçin:
   - **Arızalar** sayfasında telefonların `0532***4567`, e-postaların `a***@kurum.com.tr` şeklinde canlı maskelendiğini gösterin.
   - **Müşteriler** sayfasına girerek PostgreSQL `42501 permission denied for table customers` yetki engelini ve altındaki maskeli `vw_masked_customer_tickets` görünümünü gösterin.
   - **Raporlar → `vw_monthly_revenue`** sekmesinde finansal veriye erişimin engellendiğini gösterin.
