using System.Data;
using Npgsql;
using TechTrack.Models;

namespace TechTrack.Services
{
    /// <summary>
    /// Canlı PostgreSQL veri erişim servisi.
    /// Her işlem kendi transaction'ı içinde `SET LOCAL ROLE <aktif_rol>` çalıştırarak
    /// PostgreSQL GRANT/REVOKE yetkilendirmesini ve veri maskelemeyi veritabanı seviyesinde uygular.
    /// </summary>
    public class PostgresDataService : IPostgresDataService
    {
        private readonly string _connectionString;

        public PostgresDataService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("PostgresConnection")
                ?? throw new InvalidOperationException("PostgresConnection bağlantı dizesi appsettings.json içinde tanımlanmalıdır.");
        }

        private static string ValidateRole(string role)
        {
            return DbRoles.Allowed.Contains(role) ? role : DbRoles.Admin;
        }

        private T ExecuteWithRole<T>(string role, Func<NpgsqlConnection, NpgsqlTransaction, T> work)
        {
            var safeRole = ValidateRole(role);
            using var conn = new NpgsqlConnection(_connectionString);
            conn.Open();
            using var tx = conn.BeginTransaction();
            using (var roleCmd = new NpgsqlCommand($"SET LOCAL ROLE {safeRole};", conn, tx))
            {
                roleCmd.ExecuteNonQuery();
            }

            var result = work(conn, tx);
            tx.Commit();
            return result;
        }

        private void ExecuteWithRole(string role, Action<NpgsqlConnection, NpgsqlTransaction> work)
        {
            ExecuteWithRole(role, (conn, tx) =>
            {
                work(conn, tx);
                return true;
            });
        }

        public static string FormatPostgresError(PostgresException ex, string activeRole)
        {
            return ex.SqlState switch
            {
                "42501" => $"[PostgreSQL Yetki Hatası - 42501] Aktif rol ({activeRole}) bu işlem için yetkili değil: {ex.MessageText}",
                "23505" => $"[PostgreSQL UNIQUE Kısıt İhlali - {ex.ConstraintName}] Bu değer zaten sistemde kayıtlı: {ex.Detail ?? ex.MessageText}",
                "23503" => $"[PostgreSQL FOREIGN KEY Kısıt İhlali - {ex.ConstraintName}] İlişkili kayıt bulunduğu için işlem engellendi (ON DELETE RESTRICT): {ex.Detail ?? ex.MessageText}",
                "23514" => $"[PostgreSQL CHECK Kısıt İhlali - {ex.ConstraintName}] Geçersiz veri değeri: {ex.MessageText}",
                "P0001" or "P0002" => $"[PostgreSQL Stored Procedure Hatası] {ex.MessageText}",
                _ => $"[PostgreSQL Hatası - {ex.SqlState}] {ex.MessageText}"
            };
        }

        // =====================================================================
        // KPI / İSTATİSTİK ÖZETİ
        // =====================================================================
        public StatsSummaryViewModel GetStatsSummary(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    SELECT
                        (SELECT COUNT(*) FROM devices) AS total_devices,
                        (SELECT COUNT(*) FROM fault_tickets) AS total_tickets,
                        (SELECT COUNT(*) FROM fault_tickets WHERE status IN ('ACIK', 'INCELENIYOR', 'PARCA_BEKLIYOR')) AS pending_tickets,
                        (SELECT COUNT(*) FROM fault_tickets WHERE status = 'TAMAMLANDI') AS resolved_tickets,
                        (SELECT COUNT(*) FROM fault_tickets WHERE priority >= 4 AND status IN ('ACIK', 'INCELENIYOR', 'PARCA_BEKLIYOR')) AS critical_tickets;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                r.Read();

                return new StatsSummaryViewModel
                {
                    TotalDevices = Convert.ToInt32(r["total_devices"]),
                    TotalTickets = Convert.ToInt32(r["total_tickets"]),
                    PendingTickets = Convert.ToInt32(r["pending_tickets"]),
                    ResolvedTickets = Convert.ToInt32(r["resolved_tickets"]),
                    CriticalTickets = Convert.ToInt32(r["critical_tickets"])
                };
            });
        }

        // =====================================================================
        // MÜŞTERİLER, TEKNİSYENLER, KATEGORİLER
        // =====================================================================
        public List<CustomerRecord> GetCustomers(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                // role_technician bu sorguyu çalıştırdığında PostgreSQL doğrudan 42501 permission denied fırlatır!
                const string sql = @"
                    SELECT id, full_name, email, phone, address, created_at
                    FROM customers
                    ORDER BY id DESC;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<CustomerRecord>();
                while (r.Read())
                {
                    list.Add(new CustomerRecord
                    {
                        Id = r.GetInt32(0),
                        FullName = r.GetString(1),
                        Email = r.GetString(2),
                        Phone = r.GetString(3),
                        Address = r.GetString(4),
                        CreatedAt = r.GetDateTime(5)
                    });
                }
                return list;
            });
        }

        public int CreateCustomer(CustomerRecord model, string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    INSERT INTO customers (full_name, email, phone, address)
                    VALUES (@full_name, @email, @phone, @address)
                    RETURNING id;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("full_name", model.FullName.Trim());
                cmd.Parameters.AddWithValue("email", model.Email.Trim());
                cmd.Parameters.AddWithValue("phone", model.Phone.Trim());
                cmd.Parameters.AddWithValue("address", model.Address?.Trim() ?? string.Empty);

                return Convert.ToInt32(cmd.ExecuteScalar());
            });
        }

        public List<TechnicianRecord> GetTechnicians(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    SELECT id, full_name, specialty, email, is_active
                    FROM technicians
                    ORDER BY full_name;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<TechnicianRecord>();
                while (r.Read())
                {
                    list.Add(new TechnicianRecord
                    {
                        Id = r.GetInt32(0),
                        FullName = r.GetString(1),
                        Specialty = r.GetString(2),
                        Email = r.GetString(3),
                        IsActive = r.GetBoolean(4)
                    });
                }
                return list;
            });
        }

        public List<DeviceCategoryRecord> GetCategories(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    SELECT id, name, description
                    FROM device_categories
                    ORDER BY name;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<DeviceCategoryRecord>();
                while (r.Read())
                {
                    list.Add(new DeviceCategoryRecord
                    {
                        Id = r.GetInt32(0),
                        Name = r.GetString(1),
                        Description = r.GetString(2)
                    });
                }
                return list;
            });
        }

        // =====================================================================
        // CİHAZLAR (CRUD + fn_is_under_warranty + rol bazlı maskeleme)
        // =====================================================================
        public List<DeviceItem> GetDevices(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                var safeRole = ValidateRole(role);
                string sql;

                if (safeRole == DbRoles.Technician)
                {
                    // Teknisyen rolü customers tablosuna erişemez; güvenli view üzerinden okur ve iletişim bilgisi gizlenir
                    sql = @"
                        SELECT
                            d.id,
                            d.customer_id,
                            d.category_id,
                            d.brand,
                            d.model,
                            d.serial_number,
                            d.purchase_date,
                            d.warranty_end_date,
                            dc.name AS category_name,
                            COALESCE(vh.customer_name, 'Müşteri #' || d.customer_id) AS customer_name,
                            COALESCE(vm.masked_email, '***@***') AS customer_email,
                            COALESCE(vm.masked_phone, '05** *** ****') AS customer_phone,
                            fn_is_under_warranty(d.id) AS is_under_warranty
                        FROM devices d
                        JOIN device_categories dc ON dc.id = d.category_id
                        LEFT JOIN vw_device_fault_history vh ON vh.device_id = d.id
                        LEFT JOIN LATERAL (
                            SELECT masked_email, masked_phone
                            FROM vw_masked_customer_tickets
                            WHERE serial_number = d.serial_number
                            LIMIT 1
                        ) vm ON TRUE
                        ORDER BY d.id DESC;";
                }
                else
                {
                    sql = @"
                        SELECT
                            d.id,
                            d.customer_id,
                            d.category_id,
                            d.brand,
                            d.model,
                            d.serial_number,
                            d.purchase_date,
                            d.warranty_end_date,
                            dc.name AS category_name,
                            c.full_name AS customer_name,
                            c.email AS customer_email,
                            c.phone AS customer_phone,
                            fn_is_under_warranty(d.id) AS is_under_warranty
                        FROM devices d
                        JOIN device_categories dc ON dc.id = d.category_id
                        JOIN customers c ON c.id = d.customer_id
                        ORDER BY d.id DESC;";
                }

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<DeviceItem>();
                while (r.Read())
                {
                    list.Add(new DeviceItem
                    {
                        Id = r.GetInt32(0),
                        CustomerId = r.GetInt32(1),
                        CategoryId = r.GetInt32(2),
                        Brand = r.GetString(3),
                        Model = r.GetString(4),
                        SerialNumber = r.GetString(5),
                        PurchaseDate = r.GetDateTime(6),
                        WarrantyEndDate = r.IsDBNull(7) ? null : r.GetDateTime(7),
                        CategoryName = r.GetString(8),
                        CustomerName = r.GetString(9),
                        CustomerEmail = r.GetString(10),
                        CustomerPhone = r.GetString(11),
                        IsUnderWarranty = r.GetBoolean(12),
                        IsMasked = safeRole == DbRoles.Technician
                    });
                }
                return list;
            });
        }

        public DeviceItem? GetDeviceById(int id, string role)
        {
            return GetDevices(role).FirstOrDefault(d => d.Id == id);
        }

        public int CreateDevice(DeviceFormModel model, string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    INSERT INTO devices (customer_id, category_id, brand, model, serial_number, purchase_date, warranty_end_date)
                    VALUES (@customer_id, @category_id, @brand, @model, @serial_number, @purchase_date, @warranty_end_date)
                    RETURNING id;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("customer_id", model.CustomerId);
                cmd.Parameters.AddWithValue("category_id", model.CategoryId);
                cmd.Parameters.AddWithValue("brand", model.Brand.Trim());
                cmd.Parameters.AddWithValue("model", model.Model.Trim());
                cmd.Parameters.AddWithValue("serial_number", model.SerialNumber.Trim());
                cmd.Parameters.AddWithValue("purchase_date", model.PurchaseDate.Date);
                cmd.Parameters.AddWithValue("warranty_end_date", (object?)model.WarrantyEndDate?.Date ?? DBNull.Value);

                return Convert.ToInt32(cmd.ExecuteScalar());
            });
        }

        public void UpdateDevice(DeviceFormModel model, string role)
        {
            ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    UPDATE devices
                       SET customer_id       = @customer_id,
                           category_id       = @category_id,
                           brand             = @brand,
                           model             = @model,
                           serial_number     = @serial_number,
                           purchase_date     = @purchase_date,
                           warranty_end_date = @warranty_end_date
                     WHERE id = @id;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("id", model.Id);
                cmd.Parameters.AddWithValue("customer_id", model.CustomerId);
                cmd.Parameters.AddWithValue("category_id", model.CategoryId);
                cmd.Parameters.AddWithValue("brand", model.Brand.Trim());
                cmd.Parameters.AddWithValue("model", model.Model.Trim());
                cmd.Parameters.AddWithValue("serial_number", model.SerialNumber.Trim());
                cmd.Parameters.AddWithValue("purchase_date", model.PurchaseDate.Date);
                cmd.Parameters.AddWithValue("warranty_end_date", (object?)model.WarrantyEndDate?.Date ?? DBNull.Value);

                cmd.ExecuteNonQuery();
            });
        }

        public void DeleteDevice(int id, string role)
        {
            ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = "DELETE FROM devices WHERE id = @id;";
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("id", id);
                cmd.ExecuteNonQuery();
            });
        }

        // =====================================================================
        // ARIZA KAYITLARI (sp_create_fault_ticket, sp_complete_ticket, CRUD)
        // =====================================================================
        public List<FaultTicketItem> GetTickets(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                var safeRole = ValidateRole(role);
                string sql;

                if (safeRole == DbRoles.Technician)
                {
                    // Teknisyen müşteri bilgilerini YALNIZCA vw_masked_customer_tickets üzerinden maskeli olarak görür
                    sql = @"
                        SELECT
                            t.id,
                            t.device_id,
                            t.technician_id,
                            t.title,
                            t.description,
                            t.status,
                            t.priority,
                            t.created_at,
                            t.closed_at,
                            vm.device_name,
                            vm.serial_number,
                            dc.name AS category_name,
                            vm.customer_name,
                            vm.masked_email AS customer_email,
                            vm.masked_phone AS customer_phone,
                            vm.technician_name,
                            vm.is_under_warranty,
                            COALESCE((SELECT SUM(rl.cost) FROM repair_logs rl WHERE rl.ticket_id = t.id), 0.00) AS total_repair_cost,
                            p.total_amount AS payment_amount,
                            p.payment_status
                        FROM fault_tickets t
                        JOIN vw_masked_customer_tickets vm ON vm.ticket_id = t.id
                        JOIN devices d ON d.id = t.device_id
                        JOIN device_categories dc ON dc.id = d.category_id
                        LEFT JOIN payments p ON p.ticket_id = t.id
                        ORDER BY t.created_at DESC;";
                }
                else
                {
                    sql = @"
                        SELECT
                            t.id,
                            t.device_id,
                            t.technician_id,
                            t.title,
                            t.description,
                            t.status,
                            t.priority,
                            t.created_at,
                            t.closed_at,
                            d.brand || ' ' || d.model AS device_name,
                            d.serial_number,
                            dc.name AS category_name,
                            c.full_name AS customer_name,
                            c.email AS customer_email,
                            c.phone AS customer_phone,
                            COALESCE(tech.full_name, 'Atanmadı') AS technician_name,
                            fn_is_under_warranty(d.id) AS is_under_warranty,
                            COALESCE((SELECT SUM(rl.cost) FROM repair_logs rl WHERE rl.ticket_id = t.id), 0.00) AS total_repair_cost,
                            p.total_amount AS payment_amount,
                            p.payment_status
                        FROM fault_tickets t
                        JOIN devices d ON d.id = t.device_id
                        JOIN device_categories dc ON dc.id = d.category_id
                        JOIN customers c ON c.id = d.customer_id
                        LEFT JOIN technicians tech ON tech.id = t.technician_id
                        LEFT JOIN payments p ON p.ticket_id = t.id
                        ORDER BY t.created_at DESC;";
                }

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<FaultTicketItem>();
                while (r.Read())
                {
                    list.Add(new FaultTicketItem
                    {
                        Id = r.GetInt32(0),
                        DeviceId = r.GetInt32(1),
                        TechnicianId = r.IsDBNull(2) ? null : r.GetInt32(2),
                        Title = r.GetString(3),
                        Description = r.GetString(4),
                        Status = r.GetString(5),
                        Priority = r.GetInt32(6),
                        CreatedAt = r.GetDateTime(7),
                        ClosedAt = r.IsDBNull(8) ? null : r.GetDateTime(8),
                        DeviceName = r.GetString(9),
                        SerialNumber = r.GetString(10),
                        CategoryName = r.GetString(11),
                        CustomerName = r.GetString(12),
                        CustomerEmail = r.GetString(13),
                        CustomerPhone = r.GetString(14),
                        TechnicianName = r.GetString(15),
                        IsUnderWarranty = r.GetBoolean(16),
                        TotalRepairCost = r.GetDecimal(17),
                        PaymentAmount = r.IsDBNull(18) ? null : r.GetDecimal(18),
                        PaymentStatus = r.IsDBNull(19) ? null : r.GetString(19),
                        IsMasked = safeRole == DbRoles.Technician
                    });
                }
                return list;
            });
        }

        public FaultTicketItem? GetTicketById(int id, string role)
        {
            return GetTickets(role).FirstOrDefault(t => t.Id == id);
        }

        public int CreateTicketViaProcedure(TicketCreateFormModel model, string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = "CALL sp_create_fault_ticket(@p_device_id, @p_technician_id, @p_title, @p_description, @p_priority, @p_ticket_id);";
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("p_device_id", model.DeviceId);
                cmd.Parameters.AddWithValue("p_technician_id", (object?)model.TechnicianId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("p_title", model.Title.Trim());
                cmd.Parameters.AddWithValue("p_description", model.Description.Trim());
                cmd.Parameters.AddWithValue("p_priority", model.Priority);

                var outParam = new NpgsqlParameter("p_ticket_id", NpgsqlTypes.NpgsqlDbType.Integer)
                {
                    Direction = ParameterDirection.InputOutput,
                    Value = DBNull.Value
                };
                cmd.Parameters.Add(outParam);

                cmd.ExecuteNonQuery();
                return outParam.Value == DBNull.Value ? 0 : Convert.ToInt32(outParam.Value);
            });
        }

        public void UpdateTicket(TicketEditFormModel model, string role)
        {
            ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    UPDATE fault_tickets
                       SET technician_id = @technician_id,
                           title         = @title,
                           description   = @description,
                           status        = @status,
                           priority      = @priority,
                           closed_at     = CASE
                                               WHEN @status = 'TAMAMLANDI' AND closed_at IS NULL THEN CURRENT_TIMESTAMP
                                               WHEN @status <> 'TAMAMLANDI' THEN NULL
                                               ELSE closed_at
                                           END
                     WHERE id = @id;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("id", model.Id);
                cmd.Parameters.AddWithValue("technician_id", (object?)model.TechnicianId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("title", model.Title.Trim());
                cmd.Parameters.AddWithValue("description", model.Description.Trim());
                cmd.Parameters.AddWithValue("status", model.Status);
                cmd.Parameters.AddWithValue("priority", model.Priority);

                cmd.ExecuteNonQuery();
            });
        }

        public void DeleteTicket(int id, string role)
        {
            ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = "DELETE FROM fault_tickets WHERE id = @id;";
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("id", id);
                cmd.ExecuteNonQuery();
            });
        }

        public List<RepairLogItem> GetRepairLogs(int ticketId, string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    SELECT
                        rl.id,
                        rl.ticket_id,
                        rl.technician_id,
                        COALESCE(t.full_name, 'Sistem') AS technician_name,
                        rl.action_taken,
                        rl.part_used,
                        rl.cost,
                        rl.logged_at
                    FROM repair_logs rl
                    LEFT JOIN technicians t ON t.id = rl.technician_id
                    WHERE rl.ticket_id = @ticket_id
                    ORDER BY rl.logged_at ASC, rl.id ASC;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("ticket_id", ticketId);
                using var r = cmd.ExecuteReader();
                var list = new List<RepairLogItem>();
                while (r.Read())
                {
                    list.Add(new RepairLogItem
                    {
                        Id = r.GetInt32(0),
                        TicketId = r.GetInt32(1),
                        TechnicianId = r.IsDBNull(2) ? null : r.GetInt32(2),
                        TechnicianName = r.GetString(3),
                        ActionTaken = r.GetString(4),
                        PartUsed = r.IsDBNull(5) ? null : r.GetString(5),
                        Cost = r.GetDecimal(6),
                        LoggedAt = r.GetDateTime(7)
                    });
                }
                return list;
            });
        }

        public void AddRepairLog(RepairLogFormModel model, string role)
        {
            ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    INSERT INTO repair_logs (ticket_id, technician_id, action_taken, part_used, cost, logged_at)
                    VALUES (@ticket_id, @technician_id, @action_taken, @part_used, @cost, CURRENT_TIMESTAMP);";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("ticket_id", model.TicketId);
                cmd.Parameters.AddWithValue("technician_id", (object?)model.TechnicianId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("action_taken", model.ActionTaken.Trim());
                cmd.Parameters.AddWithValue("part_used", string.IsNullOrWhiteSpace(model.PartUsed) ? DBNull.Value : model.PartUsed.Trim());
                cmd.Parameters.AddWithValue("cost", model.Cost);
                cmd.ExecuteNonQuery();
            });
        }

        public PaymentItem? GetPaymentByTicketId(int ticketId, string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    SELECT id, ticket_id, total_amount, payment_status, paid_at
                    FROM payments
                    WHERE ticket_id = @ticket_id;";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("ticket_id", ticketId);
                using var r = cmd.ExecuteReader();
                if (!r.Read()) return null;

                return new PaymentItem
                {
                    Id = r.GetInt32(0),
                    TicketId = r.GetInt32(1),
                    TotalAmount = r.GetDecimal(2),
                    PaymentStatus = r.GetString(3),
                    PaidAt = r.IsDBNull(4) ? null : r.GetDateTime(4)
                };
            });
        }

        public void CompleteTicketViaProcedure(int ticketId, int? technicianId, string role)
        {
            ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = "CALL sp_complete_ticket(@p_ticket_id, @p_technician_id);";
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("p_ticket_id", ticketId);
                cmd.Parameters.AddWithValue("p_technician_id", (object?)technicianId ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            });
        }

        public void MarkPaymentPaid(int ticketId, string role)
        {
            ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = @"
                    UPDATE payments
                       SET payment_status = 'ODENDI',
                           paid_at        = CURRENT_TIMESTAMP
                     WHERE ticket_id = @ticket_id
                       AND payment_status = 'BEKLIYOR';";

                using var cmd = new NpgsqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("ticket_id", ticketId);
                cmd.ExecuteNonQuery();
            });
        }

        // =====================================================================
        // 5 ADET POSTGRESQL VIEW SORGULARI
        // =====================================================================
        public List<ActiveTicketViewRow> GetActiveTicketsView(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = "SELECT * FROM vw_active_tickets;";
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<ActiveTicketViewRow>();
                while (r.Read())
                {
                    list.Add(new ActiveTicketViewRow
                    {
                        TicketId = r.GetInt32(r.GetOrdinal("ticket_id")),
                        Title = r.GetString(r.GetOrdinal("title")),
                        Description = r.GetString(r.GetOrdinal("description")),
                        Status = r.GetString(r.GetOrdinal("status")),
                        Priority = r.GetInt32(r.GetOrdinal("priority")),
                        CreatedAt = r.GetDateTime(r.GetOrdinal("created_at")),
                        DeviceId = r.GetInt32(r.GetOrdinal("device_id")),
                        DeviceName = r.GetString(r.GetOrdinal("device_name")),
                        SerialNumber = r.GetString(r.GetOrdinal("serial_number")),
                        CategoryName = r.GetString(r.GetOrdinal("category_name")),
                        IsUnderWarranty = r.GetBoolean(r.GetOrdinal("is_under_warranty")),
                        CustomerName = r.GetString(r.GetOrdinal("customer_name")),
                        TechnicianName = r.GetString(r.GetOrdinal("technician_name")),
                        TechnicianSpecialty = r.GetString(r.GetOrdinal("technician_specialty"))
                    });
                }
                return list;
            });
        }

        public List<TechnicianWorkloadViewRow> GetTechnicianWorkloadView(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = "SELECT * FROM vw_technician_workload;";
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<TechnicianWorkloadViewRow>();
                while (r.Read())
                {
                    list.Add(new TechnicianWorkloadViewRow
                    {
                        TechnicianId = r.GetInt32(r.GetOrdinal("technician_id")),
                        TechnicianName = r.GetString(r.GetOrdinal("technician_name")),
                        Specialty = r.GetString(r.GetOrdinal("specialty")),
                        IsActive = r.GetBoolean(r.GetOrdinal("is_active")),
                        ActiveTickets = Convert.ToInt32(r["active_tickets"]),
                        CompletedTickets = Convert.ToInt32(r["completed_tickets"]),
                        CancelledTickets = Convert.ToInt32(r["cancelled_tickets"]),
                        TotalTickets = Convert.ToInt32(r["total_tickets"])
                    });
                }
                return list;
            });
        }

        public List<DeviceFaultHistoryViewRow> GetDeviceFaultHistoryView(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = "SELECT * FROM vw_device_fault_history;";
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<DeviceFaultHistoryViewRow>();
                while (r.Read())
                {
                    list.Add(new DeviceFaultHistoryViewRow
                    {
                        DeviceId = r.GetInt32(r.GetOrdinal("device_id")),
                        DeviceName = r.GetString(r.GetOrdinal("device_name")),
                        SerialNumber = r.GetString(r.GetOrdinal("serial_number")),
                        CategoryName = r.GetString(r.GetOrdinal("category_name")),
                        CustomerName = r.GetString(r.GetOrdinal("customer_name")),
                        IsUnderWarranty = r.GetBoolean(r.GetOrdinal("is_under_warranty")),
                        TotalFaults = Convert.ToInt32(r["total_faults"]),
                        LastFaultDate = r.IsDBNull(r.GetOrdinal("last_fault_date")) ? null : r.GetDateTime(r.GetOrdinal("last_fault_date")),
                        TotalRepairCost = r.GetDecimal(r.GetOrdinal("total_repair_cost"))
                    });
                }
                return list;
            });
        }

        public List<MonthlyRevenueViewRow> GetMonthlyRevenueView(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = "SELECT * FROM vw_monthly_revenue;";
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<MonthlyRevenueViewRow>();
                while (r.Read())
                {
                    list.Add(new MonthlyRevenueViewRow
                    {
                        RevenueMonth = r.GetString(r.GetOrdinal("revenue_month")),
                        CompletedTickets = Convert.ToInt32(r["completed_tickets"]),
                        WarrantyCoveredCount = Convert.ToInt32(r["warranty_covered_count"]),
                        TotalBilledAmount = r.GetDecimal(r.GetOrdinal("total_billed_amount")),
                        CollectedRevenue = r.GetDecimal(r.GetOrdinal("collected_revenue")),
                        PendingRevenue = r.GetDecimal(r.GetOrdinal("pending_revenue"))
                    });
                }
                return list;
            });
        }

        public List<MaskedCustomerTicketViewRow> GetMaskedCustomerTicketsView(string role)
        {
            return ExecuteWithRole(role, (conn, tx) =>
            {
                const string sql = "SELECT * FROM vw_masked_customer_tickets;";
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                using var r = cmd.ExecuteReader();
                var list = new List<MaskedCustomerTicketViewRow>();
                while (r.Read())
                {
                    list.Add(new MaskedCustomerTicketViewRow
                    {
                        TicketId = r.GetInt32(r.GetOrdinal("ticket_id")),
                        Title = r.GetString(r.GetOrdinal("title")),
                        Status = r.GetString(r.GetOrdinal("status")),
                        Priority = r.GetInt32(r.GetOrdinal("priority")),
                        CreatedAt = r.GetDateTime(r.GetOrdinal("created_at")),
                        ClosedAt = r.IsDBNull(r.GetOrdinal("closed_at")) ? null : r.GetDateTime(r.GetOrdinal("closed_at")),
                        DeviceName = r.GetString(r.GetOrdinal("device_name")),
                        SerialNumber = r.GetString(r.GetOrdinal("serial_number")),
                        CustomerName = r.GetString(r.GetOrdinal("customer_name")),
                        MaskedEmail = r.GetString(r.GetOrdinal("masked_email")),
                        MaskedPhone = r.GetString(r.GetOrdinal("masked_phone")),
                        TechnicianName = r.GetString(r.GetOrdinal("technician_name")),
                        IsUnderWarranty = r.GetBoolean(r.GetOrdinal("is_under_warranty"))
                    });
                }
                return list;
            });
        }
    }
}
