using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using MottoLaundry.Data;
using MottoLaundry.Models;

namespace MottoLaundry.Repository
{
    public class OrderRepository : IOrderRepository
    {

        private readonly IDatabaseConnection _database;

        public OrderRepository(IDatabaseConnection database)
        {
            _database = database;
        }

        // ==========================================
        // SECTION 1: LOOKUP OPERATIONS
        // ==========================================

        //  Checks whether the inserted tracking number already exists within the database
        public async Task<bool> TrackingNumberExistsAsync(
            string trackingNumber)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM Orders
                WHERE TrackingNumber = @TrackingNumber;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@TrackingNumber", SqlDbType.VarChar, 50
            ).Value = trackingNumber;

            await connection.OpenAsync();

            return Convert.ToInt32(
                await command.ExecuteScalarAsync()) > 0;
        }

        //  Checks whether the Service code trying to enter exist within the business database
        public async Task<bool> ServiceCodeExistsAsync(
            string serviceCode)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM Service
                WHERE ServiceCode = @ServiceCode;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@ServiceCode", SqlDbType.VarChar, 10
            ).Value = serviceCode;

            await connection.OpenAsync();

            return Convert.ToInt32(
                await command.ExecuteScalarAsync()) > 0;
        }

        public async Task<List<string>> GetServiceCodesAsync()
        {
            var codes = new List<string>();

            const string sql =
                "SELECT ServiceCode FROM Service;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            await connection.OpenAsync();

            using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                codes.Add(reader.GetString(0).Trim());
            }

            return codes;
        }

        // ==========================================
        // SERVICE LOOKUP FOR ADD ORDER
        // ==========================================

        public async Task<List<ServiceModel>> GetServicesAsync()    
        {
            var services = new List<ServiceModel>();

            const string sql = @"
                SELECT ServiceCode, ServiceName
                FROM Service
                ORDER BY ServiceName, ServiceCode;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            await connection.OpenAsync();

            using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                services.Add(new ServiceModel
                {
                    ServiceCode = reader.GetString(0).Trim(),

                    ServiceName = reader.IsDBNull(1)
                        ? reader.GetString(0).Trim()
                        : reader.GetString(1).Trim()
                });
            }

            return services;
        }

        // ==========================================
        // SECTION 2: EMPLOYEE LOOKUP
        // ==========================================

        public async Task<List<EmployeeModel>> GetActiveEmployeesAsync()
        {
            var employees = new List<EmployeeModel>();

            const string sql = @"
                SELECT EmployeeID, EmployeeName
                FROM Employee
                WHERE IsActive = 1
                ORDER BY EmployeeName, EmployeeID;";

            using var connection = _database.CreateConnection();
            using var command = new SqlCommand(sql, connection);

            await connection.OpenAsync();

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                string name = reader.GetString(1).Trim();
                employees.Add(new EmployeeModel
                {
                    EmployeeID = reader.GetInt32(0),
                    EmployeeName = name,
                    DisplayName = name
                });
            }

            return employees;
        }

        public async Task<int?> GetActiveEmployeeIdByNameAsync(
            string employeeName)
        {
            if (string.IsNullOrWhiteSpace(employeeName))
                return null;

            const string sql = @"
                SELECT EmployeeID
                FROM Employee
                WHERE IsActive = 1
                  AND LOWER(LTRIM(RTRIM(EmployeeName))) =
                      LOWER(@EmployeeName);";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@EmployeeName", SqlDbType.VarChar, 100
            ).Value = employeeName.Trim();

            await connection.OpenAsync();

            using var reader =
                await command.ExecuteReaderAsync();

            int? employeeId = null;

            while (await reader.ReadAsync())
            {
                if (employeeId.HasValue)
                {
                    throw new InvalidOperationException(
                        $"Multiple active employees are named " +
                        $"'{employeeName}'. Use a unique employee name.");
                }

                employeeId = reader.GetInt32(0);
            }

            return employeeId;
        }

        public async Task<string> GetEmployeeNameByIdAsync(
            int employeeId)
        {
            const string sql = @"
                SELECT EmployeeName
                FROM Employee
                WHERE EmployeeID = @EmployeeID;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@EmployeeID", SqlDbType.Int
            ).Value = employeeId;

            await connection.OpenAsync();

            object? result =
                await command.ExecuteScalarAsync();

            return result == null || result == DBNull.Value
                ? ""
                : Convert.ToString(result) ?? "";
        }

        public async Task<bool> ActiveEmployeeExistsAsync(
            int employeeId)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM Employee
                WHERE EmployeeID = @EmployeeID
                  AND IsActive = 1;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@EmployeeID", SqlDbType.Int
            ).Value = employeeId;

            await connection.OpenAsync();

            return Convert.ToInt32(
                await command.ExecuteScalarAsync()) > 0;
        }

        // ==========================================
        // SECTION 3: STORAGE LOOKUP
        // ==========================================

        public async Task<List<StorageModel>>
            GetActiveStorageLocationsAsync()
        {
            var locations = new List<StorageModel>();

            const string sql = @"
                SELECT
                    StorageID,
                    StorageCode,
                    StorageName
                FROM Storage
                WHERE IsActive = 1
                ORDER BY StorageName;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            await connection.OpenAsync();

            using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                locations.Add(new StorageModel
                {
                    StorageID = reader.GetInt32(0),

                    StorageCode =
                        reader.GetString(1).Trim(),

                    StorageName =
                        reader.GetString(2).Trim()
                });
            }

            return locations;
        }

        // ==========================================
        // SECTION 4: RETRIEVE ORDERS
        // ==========================================

        public async Task<List<OrderModel>> GetOrdersAsync()
        {
            var orders = new List<OrderModel>();

            const string sql = @"
                SELECT
                    o.OrderID,
                    o.TrackingNumber,
                    c.CustomerName,
                    c.CustomerEmail,
                    s.ServiceCode,
                    o.LoadQuantity,
                    o.QuantityIn,
                    o.QuantityOut,
                    o.TurnaroundTime,
                    o.IntakeDate,
                    o.ServiceStatus,
                    o.Remarks,
                    o.DispatchedDate,
                    o.StorageID,
                    st.StorageCode,
                    o.BagQuantity,
                    s.ServiceName,
                    o.IssueStatus

                FROM Orders o

                INNER JOIN Customer c
                    ON o.CustomerID = c.CustomerID

                INNER JOIN Service s
                    ON o.ServiceID = s.ServiceID

                LEFT JOIN Storage st
                    ON o.StorageID = st.StorageID

                ORDER BY o.IntakeDate DESC;";

            using var connection =
                _database.CreateConnection();

            await connection.OpenAsync();

            using (var command =
                new SqlCommand(sql, connection))

            using (var reader =
                await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    orders.Add(new OrderModel
                    {
                        TrackingNumber =
                            reader.GetString(1),

                        CustomerName =
                            reader.GetString(2),

                        CustomerEmail =
                            reader.IsDBNull(3)
                                ? ""
                                : reader.GetString(3),

                        ServiceCode =
                            reader.GetString(4).Trim(),

                        Load =
                            Convert.ToDouble(
                                reader.GetValue(5)),

                        QuantityIn =
                            reader.IsDBNull(6)
                                ? 0
                                : reader.GetInt32(6),

                        QuantityOut =
                            reader.IsDBNull(7)
                                ? (int?)null
                                : reader.GetInt32(7),

                        TurnaroundTime =
                            reader.IsDBNull(8)
                                ? 0
                                : reader.GetInt32(8),

                        CreatedAt =
                            reader.GetDateTime(9),

                        ServiceStatus =
                            reader.GetString(10),

                        Notes =
                            reader.IsDBNull(11)
                                ? ""
                                : reader.GetString(11),

                        IsDispatched =
                            !reader.IsDBNull(12),

                        DispatchedDate =
                            reader.IsDBNull(12)
                                ? (DateTime?)null
                                : reader.GetDateTime(12),

                        StorageID =
                            reader.IsDBNull(13)
                                ? (int?)null
                                : reader.GetInt32(13),

                        StorageCode =
                            reader.IsDBNull(14)
                                ? ""
                                : reader.GetString(14).Trim(),

                        BagQuantity =
                            reader.IsDBNull(15)
                                ? (int?)null
                                : reader.GetInt32(15),

                        ServiceName =
                            reader.IsDBNull(16)
                                ? ""
                                : reader.GetString(16),

                        // NEW: Retrieve issue status
                        IssueStatus =
                            reader.IsDBNull(17)
                                ? null
                                : reader.GetString(17)
                    });
                }
            }

            // ======================================
            // RETRIEVE PROGRESS STAGES
            // ======================================

            const string progressSql = @"
                SELECT
                    o.TrackingNumber,
                    ps.StageName,
                    op.StageStatus,
                    e.EmployeeName,
                    op.CompletedAt

                FROM OrderProgress op

                INNER JOIN Orders o
                    ON op.OrderID = o.OrderID

                INNER JOIN ProgressStage ps
                    ON op.StageID = ps.StageID

                LEFT JOIN Employee e
                    ON op.PerformedByEmployeeID = e.EmployeeID;";

            var lookup =
                new Dictionary<string, OrderModel>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (var order in orders)
            {
                lookup[order.TrackingNumber] = order;
            }

            using (var command =
                new SqlCommand(progressSql, connection))

            using (var reader =
                await command.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    string tracking =
                        reader.GetString(0);

                    if (!lookup.TryGetValue(
                        tracking, out var order))
                    {
                        continue;
                    }

                    string stageName =
                        reader.GetString(1);

                    string status =
                        reader.GetString(2);

                    StageProgress? stage = stageName switch
                    {
                        "Washing" => order.Washing,
                        "Drying" => order.Drying,
                        "Folding" => order.Folding,
                        "Packing" => order.Packing,
                        _ => null
                    };

                    if (stage == null)
                        continue;

                    stage.Status =
                        status == "Complete"
                            ? "Completed"
                            : status;

                    stage.EmployeeNameOrId =
                        reader.IsDBNull(3)
                            ? ""
                            : reader.GetString(3);

                    stage.CompletedAt =
                        reader.IsDBNull(4)
                            ? (DateTime?)null
                            : reader.GetDateTime(4);
                }
            }

            // Freeze dispatched schedule status using the saved dispatch time.
            // Active orders use the current time until they are dispatched.
            DateTime now = DateTime.Now;

            foreach (var order in orders)
            {
                DateTime referenceTime = order.DispatchedDate ?? now;

                order.ScheduleStatus =
                    referenceTime > order.CreatedAt.AddHours(order.TurnaroundTime)
                        ? "Delayed"
                        : "On Schedule";
            }

            return orders;
        }

        // ==========================================
        // SECTION 5: CREATE ORDER
        // ==========================================

        public async Task<int> AddOrderAsync(
            OrderModel order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            using var connection =
                _database.CreateConnection();

            await connection.OpenAsync();

            using var transaction =
                (SqlTransaction)
                await connection.BeginTransactionAsync();

            try
            {
                // ==================================
                // STEP 1: RETRIEVE SERVICE ID
                // ==================================

                const string serviceSql = @"
                    SELECT ServiceID
                    FROM Service
                    WHERE ServiceCode = @ServiceCode;";

                int serviceId;

                using (var command = new SqlCommand(
                    serviceSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@ServiceCode",
                        SqlDbType.VarChar, 10
                    ).Value = order.ServiceCode;

                    object? result =
                        await command.ExecuteScalarAsync();

                    if (result == null ||
                        result == DBNull.Value)
                    {
                        throw new InvalidOperationException(
                            "Service code does not exist.");
                    }

                    serviceId = Convert.ToInt32(result);
                }

                // ==================================
                // STEP 2: INSERT CUSTOMER
                // ==================================

                const string customerSql = @"
                    INSERT INTO Customer
                    (
                        CustomerName,
                        CustomerEmail
                    )
                    OUTPUT INSERTED.CustomerID
                    VALUES
                    (
                        @CustomerName,
                        @CustomerEmail
                    );";

                int customerId;

                using (var command = new SqlCommand(
                    customerSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@CustomerName",
                        SqlDbType.VarChar, 100
                    ).Value = order.CustomerName;

                    command.Parameters.Add(
                        "@CustomerEmail",
                        SqlDbType.VarChar, 254
                    ).Value =
                        string.IsNullOrWhiteSpace(
                            order.CustomerEmail)
                            ? DBNull.Value
                            : order.CustomerEmail;

                    customerId = Convert.ToInt32(
                        await command.ExecuteScalarAsync());
                }

                // ==================================
                // STEP 3: INSERT ORDER
                // ==================================

                // NEW:
                // Initialize IssueStatus based on Remarks.
                // No note = NULL
                // With note = Issue

                const string orderSql = @"
                    INSERT INTO Orders
                    (
                        TrackingNumber,
                        CustomerID,
                        ServiceID,
                        LoadQuantity,
                        QuantityIn,
                        QuantityOut,
                        BagQuantity,
                        TurnaroundTime,
                        StorageID,
                        IntakeDate,
                        DispatchedDate,
                        ServiceStatus,
                        Remarks,
                        IssueStatus
                    )
                    OUTPUT INSERTED.OrderID
                    VALUES
                    (
                        @TrackingNumber,
                        @CustomerID,
                        @ServiceID,
                        @LoadQuantity,
                        @QuantityIn,
                        NULL,
                        NULL,
                        @TurnaroundTime,
                        NULL,
                        @IntakeDate,
                        NULL,
                        @ServiceStatus,
                        @Remarks,

                        CASE
                            WHEN @Remarks IS NULL
                                THEN NULL
                            ELSE 'Issue'
                        END
                    );";

                int orderId;

                using (var command = new SqlCommand(
                    orderSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@TrackingNumber",
                        SqlDbType.VarChar, 50
                    ).Value = order.TrackingNumber;

                    command.Parameters.Add(
                        "@CustomerID",
                        SqlDbType.Int
                    ).Value = customerId;

                    command.Parameters.Add(
                        "@ServiceID",
                        SqlDbType.Int
                    ).Value = serviceId;

                    var load = command.Parameters.Add(
                        "@LoadQuantity",
                        SqlDbType.Decimal);

                    load.Precision = 10;
                    load.Scale = 2;
                    load.Value =
                        Convert.ToDecimal(order.Load);

                    command.Parameters.Add(
                        "@QuantityIn",
                        SqlDbType.Int
                    ).Value = order.QuantityIn;

                    command.Parameters.Add(
                        "@TurnaroundTime",
                        SqlDbType.Int
                    ).Value = order.TurnaroundTime;

                    command.Parameters.Add(
                        "@IntakeDate",
                        SqlDbType.DateTime
                    ).Value = order.CreatedAt;

                    command.Parameters.Add(
                        "@ServiceStatus",
                        SqlDbType.VarChar, 20
                    ).Value = order.ServiceStatus;

                    command.Parameters.Add(
                        "@Remarks",
                        SqlDbType.VarChar, 500
                    ).Value =
                        string.IsNullOrWhiteSpace(order.Notes)
                            ? DBNull.Value
                            : order.Notes;

                    orderId = Convert.ToInt32(
                        await command.ExecuteScalarAsync());
                }

                // ==================================
                // STEP 4: INITIALIZE PROGRESS STAGES
                // ==================================

                const string progressSql = @"
                    INSERT INTO OrderProgress
                    (
                        OrderID,
                        StageID,
                        StageStatus,
                        PerformedByEmployeeID,
                        StartedAt,
                        CompletedAt
                    )
                    SELECT
                        @OrderID,
                        StageID,
                        'Not Started',
                        NULL,
                        NULL,
                        NULL

                    FROM ProgressStage

                    WHERE StageName IN
                    (
                        'Washing',
                        'Drying',
                        'Folding',
                        'Packing'
                    );";

                using (var command = new SqlCommand(
                    progressSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@OrderID",
                        SqlDbType.Int
                    ).Value = orderId;

                    int inserted =
                        await command.ExecuteNonQueryAsync();

                    if (inserted != 4)
                    {
                        throw new InvalidOperationException(
                            "Exactly four progress stages must exist.");
                    }
                }

                // ==================================
                // STEP 5: COMMIT TRANSACTION
                // ==================================

                await transaction.CommitAsync();

                return orderId;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ==========================================
        // SECTION 6: UPDATE STATUS AND PROGRESS
        // ==========================================

        public async Task UpdateOrderStatusAsync(
            string trackingNumber,
            string[] statuses,
            int?[] employeeIds,
            string serviceStatus,
            string notes,
            int? quantityOut,
            int? bagQuantity,
            int? storageId)
        {
            if (statuses == null ||
                statuses.Length != 4 ||
                employeeIds == null ||
                employeeIds.Length != 4)
            {
                throw new ArgumentException(
                    "Exactly four progress stages are required.");
            }

            // Validate storage quantities.

            if (quantityOut.HasValue &&
                quantityOut.Value < 0)
            {
                throw new ArgumentException(
                    "Quantity Out cannot be negative.");
            }

            if (bagQuantity.HasValue &&
                bagQuantity.Value <= 0)
            {
                throw new ArgumentException(
                    "Quantity of Bags must be greater than zero.");
            }

            string packingStatus = statuses[3];

            // Storage quantities cannot be entered
            // before Packing starts.

            if (packingStatus == "Not Started" &&
                (quantityOut.HasValue ||
                 bagQuantity.HasValue ||
                 storageId.HasValue))
            {
                throw new InvalidOperationException(
                    "Storage details cannot be assigned " +
                    "before Packing starts.");
            }

            // Storage location is only assigned
            // when Packing is Completed.

            if (packingStatus != "Completed" &&
                storageId.HasValue)
            {
                throw new InvalidOperationException(
                    "Complete Packing before assigning " +
                    "a storage location.");
            }

            // Completed Packing requires storage details.

            if (packingStatus == "Completed")
            {
                if (!quantityOut.HasValue)
                {
                    throw new InvalidOperationException(
                        "Quantity Out is required.");
                }

                if (!bagQuantity.HasValue)
                {
                    throw new InvalidOperationException(
                        "Quantity of Bags is required.");
                }

                if (!storageId.HasValue)
                {
                    throw new InvalidOperationException(
                        "Select a storage location.");
                }
            }

            string[] stageNames =
            {
                "Washing",
                "Drying",
                "Folding",
                "Packing"
            };

            using var connection =
                _database.CreateConnection();

            await connection.OpenAsync();

            using var transaction =
                (SqlTransaction)
                await connection.BeginTransactionAsync();

            try
            {
                // ==================================
                // STEP 1: FIND EXISTING ORDER
                // ==================================

                const string findSql = @"
                    SELECT OrderID
                    FROM Orders WITH (UPDLOCK, HOLDLOCK)
                    WHERE TrackingNumber = @TrackingNumber
                      AND DispatchedDate IS NULL;";

                int orderId;

                using (var command = new SqlCommand(
                    findSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@TrackingNumber",
                        SqlDbType.VarChar, 50
                    ).Value = trackingNumber;

                    object? result =
                        await command.ExecuteScalarAsync();

                    if (result == null ||
                        result == DBNull.Value)
                    {
                        throw new InvalidOperationException(
                            "Order not found or already dispatched.");
                    }

                    orderId = Convert.ToInt32(result);
                }

                // ==================================
                // STEP 2: VALIDATE EMPLOYEES
                // ==================================

                const string employeeSql = @"
                    SELECT COUNT(1)
                    FROM Employee
                    WHERE EmployeeID = @EmployeeID
                      AND IsActive = 1;";

                for (int i = 0; i < 4; i++)
                {
                    if (!employeeIds[i].HasValue)
                        continue;

                    using var command = new SqlCommand(
                        employeeSql, connection, transaction);

                    command.Parameters.Add(
                        "@EmployeeID",
                        SqlDbType.Int
                    ).Value = employeeIds[i].Value;

                    int count = Convert.ToInt32(
                        await command.ExecuteScalarAsync());

                    if (count == 0)
                    {
                        throw new InvalidOperationException(
                            $"Employee ID {employeeIds[i]} " +
                            "does not exist or is inactive.");
                    }
                }

                // ==================================
                // STEP 3: VALIDATE STORAGE LOCATION
                // ==================================

                if (storageId.HasValue)
                {
                    const string storageSql = @"
                        SELECT COUNT(1)
                        FROM Storage WITH (UPDLOCK, HOLDLOCK)
                        WHERE StorageID = @StorageID
                          AND IsActive = 1;";

                    using var command = new SqlCommand(
                        storageSql,
                        connection,
                        transaction);

                    command.Parameters.Add(
                        "@StorageID",
                        SqlDbType.Int
                    ).Value = storageId.Value;

                    int count = Convert.ToInt32(
                        await command.ExecuteScalarAsync());

                    if (count == 0)
                    {
                        throw new InvalidOperationException(
                            "Selected storage location " +
                            "does not exist or is inactive.");
                    }
                }

                // ==================================
                // STEP 4: UPDATE ORDER AND STORAGE
                // ==================================

                // NEW: AUTOMATIC ISSUE FLAGGING
                //
                // 1. No note = NULL
                // 2. New note = Issue
                // 3. Modified note = Issue
                // 4. Unchanged note = Preserve IssueStatus
                // 5. Unchanged resolved note = Resolved

                const string updateOrderSql = @"
                    UPDATE Orders
                    SET
                        ServiceStatus = @ServiceStatus,

                        IssueStatus = CASE

                            WHEN @Remarks IS NULL
                                THEN NULL

                            WHEN IssueStatus IS NULL
                                THEN 'Issue'

                            WHEN Remarks IS NULL
                                THEN 'Issue'

                            WHEN Remarks COLLATE Latin1_General_100_BIN2
                                <> @Remarks COLLATE Latin1_General_100_BIN2
                                THEN 'Issue'

                            ELSE IssueStatus

                        END,

                        Remarks = @Remarks,
                        QuantityOut = @QuantityOut,
                        BagQuantity = @BagQuantity,
                        StorageID = @StorageID

                    WHERE OrderID = @OrderID
                      AND DispatchedDate IS NULL;";

                using (var command = new SqlCommand(
                    updateOrderSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@OrderID",
                        SqlDbType.Int
                    ).Value = orderId;

                    command.Parameters.Add(
                        "@ServiceStatus",
                        SqlDbType.VarChar, 20
                    ).Value = serviceStatus;

                    command.Parameters.Add(
                        "@Remarks",
                        SqlDbType.VarChar, 500
                    ).Value =
                        string.IsNullOrWhiteSpace(notes)
                            ? DBNull.Value
                            : notes;

                    command.Parameters.Add(
                        "@QuantityOut",
                        SqlDbType.Int
                    ).Value =
                        quantityOut.HasValue
                            ? quantityOut.Value
                            : DBNull.Value;

                    command.Parameters.Add(
                        "@BagQuantity",
                        SqlDbType.Int
                    ).Value =
                        bagQuantity.HasValue
                            ? bagQuantity.Value
                            : DBNull.Value;

                    command.Parameters.Add(
                        "@StorageID",
                        SqlDbType.Int
                    ).Value =
                        storageId.HasValue
                            ? storageId.Value
                            : DBNull.Value;

                    int affected =
                        await command.ExecuteNonQueryAsync();

                    if (affected != 1)
                    {
                        throw new InvalidOperationException(
                            "Order could not be updated.");
                    }
                }

                // ==================================
                // STEP 5: UPDATE PROGRESS STAGES
                // ==================================

                const string updateProgressSql = @"
                    UPDATE dbo.OrderProgress
                    SET
                        StageStatus = @StageStatus,
                        PerformedByEmployeeID = @EmployeeID,

                        StartedAt = CASE
                            WHEN @StageStatus = 'Not Started'
                                THEN NULL
                            ELSE COALESCE(StartedAt, GETDATE())
                        END,

                        CompletedAt = CASE
                            WHEN @StageStatus = 'Completed'
                                THEN COALESCE(CompletedAt, GETDATE())
                            ELSE NULL
                        END

                    WHERE OrderID = @OrderID
                      AND StageID = @StageID;";

                for (int i = 0; i < 4; i++)
                {
                    const string stageSql = @"
                        SELECT StageID
                        FROM ProgressStage
                        WHERE StageName = @StageName;";

                    int stageId;

                    using (var command = new SqlCommand(
                        stageSql, connection, transaction))
                    {
                        command.Parameters.Add(
                            "@StageName",
                            SqlDbType.VarChar, 50
                        ).Value = stageNames[i];

                        object? result =
                            await command.ExecuteScalarAsync();

                        if (result == null ||
                            result == DBNull.Value)
                        {
                            throw new InvalidOperationException(
                                $"Stage {stageNames[i]} is missing.");
                        }

                        stageId = Convert.ToInt32(result);
                    }

                    using var progressCommand =
                        new SqlCommand(
                            updateProgressSql,
                            connection,
                            transaction);

                    progressCommand.Parameters.Add(
                        "@OrderID",
                        SqlDbType.Int
                    ).Value = orderId;

                    progressCommand.Parameters.Add(
                        "@StageID",
                        SqlDbType.Int
                    ).Value = stageId;

                    progressCommand.Parameters.Add(
                        "@StageStatus",
                        SqlDbType.VarChar, 20
                    ).Value = statuses[i];

                    progressCommand.Parameters.Add(
                        "@EmployeeID",
                        SqlDbType.Int
                    ).Value =
                        employeeIds[i].HasValue
                            ? employeeIds[i].Value
                            : DBNull.Value;

                    int updatedRows =
                        await progressCommand.ExecuteNonQueryAsync();

                    if (updatedRows != 1)
                    {
                        throw new InvalidOperationException(
                            $"Missing or duplicate progress record " +
                            $"for {stageNames[i]}. " +
                            "Verify the four progress rows were initialized.");
                    }
                }

                // ==================================
                // STEP 6: COMMIT TRANSACTION
                // ==================================

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ==========================================
        // SECTION 7: DISPATCH
        // ==========================================

        public async Task<DateTime> DispatchOrderAsync(
            string trackingNumber)
        {
            const string sql = @"
                DECLARE @Dispatched TABLE (DispatchedDate datetime2);

                UPDATE Orders
                SET ServiceStatus = 'Dispatched',
                    DispatchedDate = GETDATE()
                OUTPUT INSERTED.DispatchedDate INTO @Dispatched

                WHERE TrackingNumber = @TrackingNumber
                  AND DispatchedDate IS NULL
                  AND ServiceStatus = 'In Storage'
                  AND QuantityOut IS NOT NULL
                  AND BagQuantity > 0
                  AND StorageID IS NOT NULL
                  x`
                  AND
                  (
                      SELECT COUNT(DISTINCT ps.StageName)
                      FROM OrderProgress op

                      INNER JOIN ProgressStage ps
                          ON op.StageID = ps.StageID

                      WHERE op.OrderID = Orders.OrderID
                        AND op.StageStatus = 'Completed'

                        AND ps.StageName IN
                        (
                            'Washing',
                            'Drying',
                            'Folding',
                            'Packing'
                        )
                  ) = 4;

                SELECT MAX(DispatchedDate)
                FROM @Dispatched
                HAVING COUNT(*) = 1;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@TrackingNumber",
                SqlDbType.VarChar, 50
            ).Value = trackingNumber;

            await connection.OpenAsync();

            object? result =
                await command.ExecuteScalarAsync();

            if (result is not DateTime dispatchedDate)
            {
                throw new InvalidOperationException(
                    "Complete all progress stages and storage " +
                    "details before dispatching the order.");
            }

            return dispatchedDate;
        }

        // ==========================================
        // SECTION 8: PHOTO UPLOAD
        // ==========================================

        public async Task AddOrderPhotoAsync(
            string trackingNumber,
            string photoPath)
        {
            const string sql = @"
                INSERT INTO OrderPhoto
                (
                    OrderID,
                    PhotoPath,
                    UploadedAt
                )
                SELECT
                    OrderID,
                    @PhotoPath,
                    GETDATE()

                FROM Orders

                WHERE TrackingNumber = @TrackingNumber
                  AND DispatchedDate IS NULL;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@TrackingNumber",
                SqlDbType.VarChar, 50
            ).Value = trackingNumber;

            command.Parameters.Add(
                "@PhotoPath",
                SqlDbType.VarChar, 255
            ).Value = photoPath;

            await connection.OpenAsync();

            int affected =
                await command.ExecuteNonQueryAsync();

            if (affected != 1)
            {
                throw new InvalidOperationException(
                    "Photo could not be saved for this order.");
            }
        }

        // ==========================================
        // SECTION 8.1: RETRIEVE ORDER PHOTOS
        // ==========================================

        public async Task RemoveOrderPhotoAsync(
            string trackingNumber,
            int photoId)
        {
            const string sql = @"
                DELETE p
                FROM dbo.OrderPhoto p
                INNER JOIN dbo.Orders o ON p.OrderID = o.OrderID
                WHERE o.TrackingNumber = @TrackingNumber
                  AND p.PhotoID = @PhotoID
                  AND o.DispatchedDate IS NULL;";

            using var connection = _database.CreateConnection();
            using var command = new SqlCommand(sql, connection);

            command.Parameters.Add("@TrackingNumber", SqlDbType.VarChar, 50)
                .Value = trackingNumber;
            command.Parameters.Add("@PhotoID", SqlDbType.Int)
                .Value = photoId;

            await connection.OpenAsync();

            if (await command.ExecuteNonQueryAsync() != 1)
            {
                throw new InvalidOperationException(
                    "Photo could not be removed. It may already be removed or the order dispatched.");
            }
        }

        public async Task<List<OrderPhotoModel>>
            GetOrderPhotosAsync(string trackingNumber)
        {
            if (string.IsNullOrWhiteSpace(trackingNumber))
            {
                throw new ArgumentException(
                    "Tracking number is required.",
                    nameof(trackingNumber));
            }

            var photos = new List<OrderPhotoModel>();

            // Retrieve all photos associated with the order.
            //
            // Dispatched orders are intentionally included
            // because their photos must remain accessible
            // for historical record viewing.

            const string sql = @"
                SELECT
                    p.PhotoID,
                    p.OrderID,
                    p.PhotoPath,
                    p.UploadedAt

                FROM dbo.OrderPhoto p

                INNER JOIN dbo.Orders o
                    ON p.OrderID = o.OrderID

                WHERE o.TrackingNumber = @TrackingNumber

                ORDER BY
                    p.UploadedAt DESC,
                    p.PhotoID DESC;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@TrackingNumber",
                SqlDbType.VarChar, 50
            ).Value = trackingNumber.Trim();

            await connection.OpenAsync();

            using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                photos.Add(new OrderPhotoModel
                {
                    PhotoID =
                        reader.GetInt32(0),

                    OrderID =
                        reader.GetInt32(1),

                    PhotoPath =
                        reader.GetString(2),

                    UploadedAt =
                        reader.GetDateTime(3)
                });
            }

            return photos;
        }

        // ==========================================
        // SECTION 9: UPDATE EXISTING ORDER
        // ==========================================

        public async Task UpdateOrderDetailsAsync(
            OrderModel order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            using var connection =
                _database.CreateConnection();

            await connection.OpenAsync();

            using var transaction =
                (SqlTransaction)
                await connection.BeginTransactionAsync();

            try
            {
                // ==================================
                // STEP 1: FIND EXISTING ORDER
                // ==================================

                const string findSql = @"
                    SELECT
                        OrderID,
                        CustomerID,
                        QuantityIn,
                        DispatchedDate

                    FROM Orders WITH (UPDLOCK, HOLDLOCK)

                    WHERE TrackingNumber = @TrackingNumber;";

                int orderId;
                int customerId;
                int? originalQuantityIn;

                using (var command = new SqlCommand(
                    findSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@TrackingNumber",
                        SqlDbType.VarChar, 50
                    ).Value = order.TrackingNumber;

                    using var reader =
                        await command.ExecuteReaderAsync();

                    if (!await reader.ReadAsync())
                    {
                        throw new InvalidOperationException(
                            "Order no longer exists.");
                    }

                    orderId = reader.GetInt32(0);

                    customerId = reader.GetInt32(1);

                    originalQuantityIn =
                        reader.IsDBNull(2)
                            ? (int?)null
                            : reader.GetInt32(2);

                    if (!reader.IsDBNull(3))
                    {
                        throw new InvalidOperationException(
                            "Dispatched orders cannot be updated.");
                    }
                }

                // ==================================
                // STEP 2: VALIDATE QUANTITY IN CHANGE
                // ==================================

                if (originalQuantityIn != order.QuantityIn)
                {
                    const string progressCheckSql = @"
                        SELECT COUNT(1)
                        FROM OrderProgress

                        WHERE OrderID = @OrderID
                          AND
                          (
                              StageStatus <> 'Not Started'
                              OR StartedAt IS NOT NULL
                              OR CompletedAt IS NOT NULL
                          );";

                    using var command = new SqlCommand(
                        progressCheckSql,
                        connection,
                        transaction);

                    command.Parameters.Add(
                        "@OrderID",
                        SqlDbType.Int
                    ).Value = orderId;

                    int startedStages = Convert.ToInt32(
                        await command.ExecuteScalarAsync());

                    if (startedStages > 0)
                    {
                        throw new InvalidOperationException(
                            "Quantity In cannot be changed " +
                            "after laundry processing has started.");
                    }
                }

                // ==================================
                // STEP 3: RETRIEVE SERVICE ID
                // ==================================

                const string serviceSql = @"
                    SELECT ServiceID
                    FROM Service
                    WHERE ServiceCode = @ServiceCode;";

                int serviceId;

                using (var command = new SqlCommand(
                    serviceSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@ServiceCode",
                        SqlDbType.VarChar, 10
                    ).Value = order.ServiceCode;

                    object? result =
                        await command.ExecuteScalarAsync();

                    if (result == null ||
                        result == DBNull.Value)
                    {
                        throw new ArgumentException(
                            "Service code does not exist.");
                    }

                    serviceId = Convert.ToInt32(result);
                }

                // ==================================
                // STEP 4: CHECK SHARED CUSTOMER
                // ==================================

                const string countSql = @"
                    SELECT COUNT(1)
                    FROM Orders WITH (UPDLOCK, HOLDLOCK)
                    WHERE CustomerID = @CustomerID;";

                int linkedOrders;

                using (var command = new SqlCommand(
                    countSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@CustomerID",
                        SqlDbType.Int
                    ).Value = customerId;

                    linkedOrders = Convert.ToInt32(
                        await command.ExecuteScalarAsync());
                }

                // ==================================
                // STEP 5: UPDATE CUSTOMER INFORMATION
                // ==================================

                if (linkedOrders > 1)
                {
                    // Preserve other orders belonging
                    // to the original customer record.

                    const string insertCustomer = @"
                        INSERT INTO Customer
                        (
                            CustomerName,
                            CustomerEmail
                        )
                        OUTPUT INSERTED.CustomerID
                        VALUES
                        (
                            @CustomerName,
                            @CustomerEmail
                        );";

                    using var command = new SqlCommand(
                        insertCustomer,
                        connection,
                        transaction);

                    command.Parameters.Add(
                        "@CustomerName",
                        SqlDbType.VarChar, 100
                    ).Value = order.CustomerName;

                    command.Parameters.Add(
                        "@CustomerEmail",
                        SqlDbType.VarChar, 254
                    ).Value =
                        string.IsNullOrWhiteSpace(
                            order.CustomerEmail)
                            ? DBNull.Value
                            : order.CustomerEmail;

                    customerId = Convert.ToInt32(
                        await command.ExecuteScalarAsync());
                }
                else
                {
                    const string updateCustomer = @"
                        UPDATE Customer
                        SET CustomerName = @CustomerName,
                            CustomerEmail = @CustomerEmail
                        WHERE CustomerID = @CustomerID;";

                    using var command = new SqlCommand(
                        updateCustomer,
                        connection,
                        transaction);

                    command.Parameters.Add(
                        "@CustomerID",
                        SqlDbType.Int
                    ).Value = customerId;

                    command.Parameters.Add(
                        "@CustomerName",
                        SqlDbType.VarChar, 100
                    ).Value = order.CustomerName;

                    command.Parameters.Add(
                        "@CustomerEmail",
                        SqlDbType.VarChar, 254
                    ).Value =
                        string.IsNullOrWhiteSpace(
                            order.CustomerEmail)
                            ? DBNull.Value
                            : order.CustomerEmail;

                    int affected =
                        await command.ExecuteNonQueryAsync();

                    if (affected != 1)
                    {
                        throw new InvalidOperationException(
                            "Customer could not be updated.");
                    }
                }

                // ==================================
                // STEP 6: UPDATE ORDER INFORMATION
                // ==================================

                const string updateSql = @"
                    UPDATE Orders
                    SET
                        CustomerID = @CustomerID,
                        ServiceID = @ServiceID,
                        LoadQuantity = @LoadQuantity,
                        QuantityIn = @QuantityIn,
                        TurnaroundTime = @TurnaroundTime

                    WHERE OrderID = @OrderID
                      AND DispatchedDate IS NULL;";

                using (var command = new SqlCommand(
                    updateSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@OrderID",
                        SqlDbType.Int
                    ).Value = orderId;

                    command.Parameters.Add(
                        "@CustomerID",
                        SqlDbType.Int
                    ).Value = customerId;

                    command.Parameters.Add(
                        "@ServiceID",
                        SqlDbType.Int
                    ).Value = serviceId;

                    var quantity = command.Parameters.Add(
                        "@LoadQuantity",
                        SqlDbType.Decimal);

                    quantity.Precision = 10;
                    quantity.Scale = 2;
                    quantity.Value =
                        Convert.ToDecimal(order.Load);

                    command.Parameters.Add(
                        "@QuantityIn",
                        SqlDbType.Int
                    ).Value = order.QuantityIn;

                    command.Parameters.Add(
                        "@TurnaroundTime",
                        SqlDbType.Int
                    ).Value = order.TurnaroundTime;

                    int affected =
                        await command.ExecuteNonQueryAsync();

                    if (affected != 1)
                    {
                        throw new InvalidOperationException(
                            "Order could not be updated.");
                    }
                }

                // ==================================
                // STEP 7: COMMIT TRANSACTION
                // ==================================

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ==========================================
        // SECTION 10: PERMANENT DELETE
        // ==========================================

        public async Task DeleteOrderAsync(
            string trackingNumber)
        {
            using var connection =
                _database.CreateConnection();

            await connection.OpenAsync();

            using var transaction =
                (SqlTransaction)
                await connection.BeginTransactionAsync();

            try
            {
                const string findSql = @"
                    SELECT OrderID
                    FROM Orders WITH (UPDLOCK, HOLDLOCK)
                    WHERE TrackingNumber = @TrackingNumber;";

                int orderId;

                using (var command = new SqlCommand(
                    findSql, connection, transaction))
                {
                    command.Parameters.Add(
                        "@TrackingNumber",
                        SqlDbType.VarChar, 50
                    ).Value = trackingNumber;

                    object? result =
                        await command.ExecuteScalarAsync();

                    if (result == null ||
                        result == DBNull.Value)
                    {
                        throw new InvalidOperationException(
                            "Order no longer exists.");
                    }

                    orderId = Convert.ToInt32(result);
                }

                foreach (string sql in new[]
                {
                    "DELETE FROM OrderPhoto WHERE OrderID = @OrderID;",
                    "DELETE FROM OrderProgress WHERE OrderID = @OrderID;",
                    "DELETE FROM Orders WHERE OrderID = @OrderID;"
                })
                {
                    using var command = new SqlCommand(
                        sql, connection, transaction);

                    command.Parameters.Add(
                        "@OrderID",
                        SqlDbType.Int
                    ).Value = orderId;

                    int affected =
                        await command.ExecuteNonQueryAsync();

                    if (sql.StartsWith(
                        "DELETE FROM Orders",
                        StringComparison.Ordinal)
                        && affected != 1)
                    {
                        throw new InvalidOperationException(
                            "Order could not be deleted.");
                    }
                }

                // Customer, Service, Employee, Storage
                // and lookup tables are intentionally retained.

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        // ==========================================
        // SECTION 11: ORDER ISSUE RESOLUTION
        // ==========================================

        public async Task<bool> ResolveOrderIssueAsync(
            string trackingNumber)
        {
            if (string.IsNullOrWhiteSpace(trackingNumber))
            {
                throw new ArgumentException(
                    "Tracking number is required.",
                    nameof(trackingNumber));
            }

            const string sql = @"
                UPDATE Orders

                SET IssueStatus = 'Resolved'

                WHERE TrackingNumber = @TrackingNumber
                  AND IssueStatus = 'Issue'
                  AND Remarks IS NOT NULL
                  AND LTRIM(RTRIM(Remarks)) <> '';";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@TrackingNumber",
                SqlDbType.VarChar, 50
            ).Value = trackingNumber.Trim();

            await connection.OpenAsync();

            int affected =
                await command.ExecuteNonQueryAsync();

            return affected == 1;
        }
        // ==========================================
        // SECTION 12: TEAM PERFORMANCE
        // ==========================================

        public async Task<List<EmployeePerformanceModel>>
            GetEmployeePerformanceAsync()
        {
            return await GetEmployeePerformanceCoreAsync(null, null);
        }

        public async Task<List<EmployeePerformanceModel>> GetEmployeePerformanceAsync(
            DateTime periodStart,
            DateTime periodEnd)
        {
            if (periodEnd <= periodStart)
                throw new ArgumentException("Invalid reporting period.");

            return await GetEmployeePerformanceCoreAsync(periodStart, periodEnd);
        }

        private async Task<List<EmployeePerformanceModel>> GetEmployeePerformanceCoreAsync(
            DateTime? periodStart,
            DateTime? periodEnd)
        {
            var employees =
                new List<EmployeePerformanceModel>();

            const string sql = @"
                WITH DispatchedProgress AS
                (
                    SELECT
                        OP.OrderID,
                        OP.PerformedByEmployeeID,
                        PS.StageName

                    FROM OrderProgress AS OP

                    INNER JOIN Orders AS O
                        ON OP.OrderID = O.OrderID

                    INNER JOIN ProgressStage AS PS
                        ON OP.StageID = PS.StageID

                    WHERE O.ServiceStatus = 'Dispatched'
                      AND OP.StageStatus = 'Completed'
                      AND (@PeriodStart IS NULL OR O.DispatchedDate >= @PeriodStart)
                      AND (@PeriodEnd IS NULL OR O.DispatchedDate < @PeriodEnd)
                )

                SELECT
                    E.EmployeeID,
                    E.EmployeeName,

                    COUNT(DISTINCT CASE
                        WHEN DP.StageName = 'Washing'
                        THEN DP.OrderID
                    END) AS Washing,

                    COUNT(DISTINCT CASE
                        WHEN DP.StageName = 'Drying'
                        THEN DP.OrderID
                    END) AS Drying,

                    COUNT(DISTINCT CASE
                        WHEN DP.StageName = 'Folding'
                        THEN DP.OrderID
                    END) AS Folding,

                    COUNT(DISTINCT CASE
                        WHEN DP.StageName = 'Packing'
                        THEN DP.OrderID
                    END) AS Packing,

                    COUNT(DISTINCT DP.OrderID)
                        AS TotalProcessedOrders

                FROM Employee AS E

                LEFT JOIN DispatchedProgress AS DP
                    ON E.EmployeeID =
                       DP.PerformedByEmployeeID

                GROUP BY
                    E.EmployeeID,
                    E.EmployeeName

                ORDER BY
                    E.EmployeeName;";

            using var connection =
                _database.CreateConnection();

            using var command =
                new SqlCommand(sql, connection);

            command.Parameters.Add("@PeriodStart", SqlDbType.DateTime2).Value =
                (object?)periodStart ?? DBNull.Value;
            command.Parameters.Add("@PeriodEnd", SqlDbType.DateTime2).Value =
                (object?)periodEnd ?? DBNull.Value;

            await connection.OpenAsync();

            using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                employees.Add(
                    new EmployeePerformanceModel
                    {
                        EmployeeID =
                            reader.GetInt32(0),

                        EmployeeName =
                            reader.GetString(1),

                        Washing =
                            reader.GetInt32(2),

                        Drying =
                            reader.GetInt32(3),

                        Folding =
                            reader.GetInt32(4),

                        Packing =
                            reader.GetInt32(5),

                        TotalProcessedOrders =
                            reader.GetInt32(6)
                    });
            }

            return employees;
        }
    }
}