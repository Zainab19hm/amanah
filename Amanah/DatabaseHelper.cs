using System.IO;
using Microsoft.Data.Sqlite;

namespace Amanah
{
    public class DatabaseHelper
    {
        // Data folder: %APPDATA%\Amanah (AMANAH_DATA can point to another folder)
        public static string DataFolder =
            Environment.GetEnvironmentVariable("AMANAH_DATA") is { Length: > 0 } custom
                ? custom
                : Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Amanah");

        public static string BackupsFolder = Path.Combine(DataFolder, "Backups");

        // Connection String
        private static string dbPath = Path.GetFullPath(Path.Combine(DataFolder, "amanah.db"));

        private static string connectionString = $"Data Source={dbPath};Pooling=False";

        // Create Database Connection
        public static SqliteConnection GetConnection()
        {
            return new SqliteConnection(connectionString);
        }

        // Create Tables if they do not exist + default settings
        public static void InitializeDatabase()
        {
            Directory.CreateDirectory(DataFolder);

            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = @"
                CREATE TABLE IF NOT EXISTS Customers (
                    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name      TEXT NOT NULL,
                    Phone     TEXT NULL,
                    Notes     TEXT NULL,
                    CreatedAt TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Transactions (
                    Id         INTEGER PRIMARY KEY AUTOINCREMENT,
                    CustomerId INTEGER NOT NULL REFERENCES Customers (Id) ON DELETE CASCADE,
                    Type       INTEGER NOT NULL,
                    Amount     INTEGER NOT NULL,
                    Date       TEXT NOT NULL,
                    DueDate    TEXT NULL,
                    Note       TEXT NULL
                );

                CREATE INDEX IF NOT EXISTS IX_Transactions_CustomerId ON Transactions (CustomerId);
                CREATE INDEX IF NOT EXISTS IX_Transactions_DueDate ON Transactions (DueDate);

                CREATE TABLE IF NOT EXISTS Settings (
                    Id           INTEGER PRIMARY KEY,
                    ShopName     TEXT NOT NULL,
                    Currency     TEXT NOT NULL,
                    ReminderText TEXT NOT NULL
                );

                -- NOCASE: Ahmad and ahmad are the same user
                CREATE TABLE IF NOT EXISTS Users (
                    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username     TEXT NOT NULL UNIQUE COLLATE NOCASE,
                    PasswordHash TEXT NOT NULL
                );

                INSERT OR IGNORE INTO Settings (Id, ShopName, Currency, ReminderText)
                VALUES (1, 'محلي', 'ل.س', @ReminderText);";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ReminderText", Settings.DefaultReminderText);
                    command.ExecuteNonQuery();
                }
            }
        }

        // Add User (sign up), returns false if the username is already taken
        public static bool AddUser(string username, string password)
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = @"INSERT INTO Users (Username, PasswordHash)
                                 VALUES (@Username, @PasswordHash)";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    command.Parameters.AddWithValue("@PasswordHash", PasswordHelper.HashPassword(password));

                    try
                    {
                        command.ExecuteNonQuery();
                        return true;
                    }
                    catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
                    {
                        // 19 = UNIQUE rule: this username already exists
                        return false;
                    }
                }
            }
        }

        // Validate User (login)
        public static bool ValidateUser(string username, string password)
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = "SELECT PasswordHash FROM Users WHERE Username = @Username";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);

                    string? storedHash = (string?)command.ExecuteScalar();

                    // null = no user with this name
                    return storedHash != null && PasswordHelper.VerifyPassword(password, storedHash);
                }
            }
        }

        // Load Customers with their balances
        public static List<Customer> LoadCustomers(DateTime today)
        {
            List<Customer> customers = new List<Customer>();

            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = "SELECT Id, Name, Phone, Notes FROM Customers";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                using (SqliteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        customers.Add(ReadCustomer(reader));
                    }
                }
            }

            // Read all transactions once, then calculate each customer
            ILookup<int, Transaction> transactions =
                ReadTransactions(null).ToLookup(t => t.CustomerId);

            foreach (Customer customer in customers)
            {
                LedgerHelper.Calculate(customer, transactions[customer.Id].ToList(), today);
            }

            return customers.OrderBy(c => c.Name).ToList();
        }

        // Get one customer (without balance)
        public static Customer? GetCustomer(int id)
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = "SELECT Id, Name, Phone, Notes FROM Customers WHERE Id = @Id";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);

                    using (SqliteDataReader reader = command.ExecuteReader())
                    {
                        return reader.Read() ? ReadCustomer(reader) : null;
                    }
                }
            }
        }

        // Add Customer to Database, returns the new ID
        public static int AddCustomer(Customer customer)
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = @"INSERT INTO Customers (Name, Phone, Notes, CreatedAt)
                                 VALUES (@Name, @Phone, @Notes, @CreatedAt);
                                 SELECT last_insert_rowid();";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Name", customer.Name);
                    command.Parameters.AddWithValue("@Phone", DbValue(customer.Phone));
                    command.Parameters.AddWithValue("@Notes", DbValue(customer.Notes));
                    command.Parameters.AddWithValue("@CreatedAt", DateTime.Now);

                    return Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }

        // Update Customer
        public static void UpdateCustomer(Customer customer)
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = @"UPDATE Customers
                                 SET Name = @Name, Phone = @Phone, Notes = @Notes
                                 WHERE Id = @Id";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", customer.Id);
                    command.Parameters.AddWithValue("@Name", customer.Name);
                    command.Parameters.AddWithValue("@Phone", DbValue(customer.Phone));
                    command.Parameters.AddWithValue("@Notes", DbValue(customer.Notes));

                    command.ExecuteNonQuery();
                }
            }
        }

        // Delete Customer and all of his transactions
        public static void DeleteCustomer(int id)
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = @"DELETE FROM Transactions WHERE CustomerId = @Id;
                                 DELETE FROM Customers WHERE Id = @Id;";

                using (SqliteTransaction transaction = connection.BeginTransaction())
                {
                    using (SqliteCommand command = new SqliteCommand(query, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@Id", id);
                        command.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
            }
        }

        // Load the transactions of one customer (oldest first)
        public static List<Transaction> LoadTransactions(int customerId)
        {
            return ReadTransactions(customerId);
        }

        // Add Transaction (debt or payment)
        public static void AddTransaction(Transaction item)
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = @"INSERT INTO Transactions (CustomerId, Type, Amount, Date, DueDate, Note)
                                 VALUES (@CustomerId, @Type, @Amount, @Date, @DueDate, @Note)";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@CustomerId", item.CustomerId);
                    command.Parameters.AddWithValue("@Type", item.IsDebt ? 1 : 0);
                    command.Parameters.AddWithValue("@Amount", item.Amount);
                    command.Parameters.AddWithValue("@Date", item.Date.Date);
                    command.Parameters.AddWithValue("@DueDate",
                        item.DueDate.HasValue ? item.DueDate.Value.Date : DBNull.Value);
                    command.Parameters.AddWithValue("@Note", DbValue(item.Note));

                    command.ExecuteNonQuery();
                }
            }
        }

        // Delete Transaction
        public static void DeleteTransaction(int id)
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = "DELETE FROM Transactions WHERE Id = @Id";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    command.ExecuteNonQuery();
                }
            }
        }

        // Load shop settings
        public static Settings LoadSettings()
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = "SELECT ShopName, Currency, ReminderText FROM Settings WHERE Id = 1";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                using (SqliteDataReader reader = command.ExecuteReader())
                {
                    reader.Read();

                    return new Settings
                    {
                        ShopName = reader.GetString(0),
                        Currency = reader.GetString(1),
                        ReminderText = reader.GetString(2)
                    };
                }
            }
        }

        // Save shop settings
        public static void SaveSettings(Settings settings)
        {
            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = @"UPDATE Settings
                                 SET ShopName = @ShopName, Currency = @Currency, ReminderText = @ReminderText
                                 WHERE Id = 1";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ShopName", settings.ShopName);
                    command.Parameters.AddWithValue("@Currency", settings.Currency);
                    command.Parameters.AddWithValue("@ReminderText", settings.ReminderText);

                    command.ExecuteNonQuery();
                }
            }
        }

        // Copy the database to a backup file
        public static void BackupDatabase(string destinationFile)
        {
            destinationFile = Path.GetFullPath(destinationFile);

            if (string.Equals(destinationFile, dbPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("اختر ملفاً غير ملف قاعدة البيانات نفسه.");
            }

            string tempFile = destinationFile + ".tmp";
            File.Delete(tempFile);

            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                // VACUUM INTO makes a complete and consistent copy
                using (SqliteCommand command = new SqliteCommand("VACUUM INTO @Path", connection))
                {
                    command.Parameters.AddWithValue("@Path", tempFile);
                    command.ExecuteNonQuery();
                }
            }

            File.Move(tempFile, destinationFile, true);
        }

        // Dated backup inside the Backups folder (keeps the last 30)
        public static string AutomaticBackup(string reason)
        {
            Directory.CreateDirectory(BackupsFolder);

            string file = Path.Combine(BackupsFolder,
                $"amanah-{reason}-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.db");

            BackupDatabase(file);

            var oldFiles = new DirectoryInfo(BackupsFolder)
                .GetFiles("amanah-*.db")
                .OrderByDescending(f => f.CreationTimeUtc)
                .Skip(30);

            foreach (FileInfo oldFile in oldFiles)
            {
                oldFile.Delete();
            }

            return file;
        }

        // One automatic backup per day
        public static void DailyBackup()
        {
            Directory.CreateDirectory(BackupsFolder);

            if (Directory.GetFiles(BackupsFolder, $"amanah-daily-{DateTime.Now:yyyy-MM-dd}*.db").Length == 0)
            {
                AutomaticBackup("daily");
            }
        }

        // Replace the database with a backup, returns the safety copy of the old data
        public static string RestoreDatabase(string sourceFile)
        {
            sourceFile = Path.GetFullPath(sourceFile);

            if (string.Equals(sourceFile, dbPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("هذا هو ملف قاعدة البيانات الحالي نفسه.");
            }

            if (!IsValidBackup(sourceFile))
            {
                throw new InvalidOperationException("هذا الملف ليس نسخة احتياطية سليمة من «أمانة».");
            }

            string safetyCopy = AutomaticBackup("before-restore");

            File.Delete(dbPath + "-wal");
            File.Delete(dbPath + "-shm");
            File.Delete(dbPath + "-journal");
            File.Copy(sourceFile, dbPath, true);

            InitializeDatabase();

            return safetyCopy;
        }

        // Check that the file is a healthy Amanah database
        private static bool IsValidBackup(string file)
        {
            try
            {
                using (SqliteConnection connection =
                       new SqliteConnection($"Data Source={file};Mode=ReadOnly;Pooling=False"))
                {
                    connection.Open();

                    using (SqliteCommand check = new SqliteCommand("PRAGMA quick_check", connection))
                    {
                        if ((string?)check.ExecuteScalar() != "ok") return false;
                    }

                    string query = @"SELECT COUNT(*) FROM sqlite_master
                                     WHERE type = 'table' AND name IN ('Customers', 'Transactions', 'Settings')";

                    using (SqliteCommand command = new SqliteCommand(query, connection))
                    {
                        return Convert.ToInt32(command.ExecuteScalar()) == 3;
                    }
                }
            }
            catch (SqliteException)
            {
                return false;
            }
        }

        private static List<Transaction> ReadTransactions(int? customerId)
        {
            List<Transaction> transactions = new List<Transaction>();

            using (SqliteConnection connection = GetConnection())
            {
                connection.Open();

                string query = @"SELECT Id, CustomerId, Type, Amount, Date, DueDate, Note
                                 FROM Transactions";

                if (customerId != null) query += " WHERE CustomerId = @CustomerId";

                query += " ORDER BY Date, Id";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    if (customerId != null)
                    {
                        command.Parameters.AddWithValue("@CustomerId", customerId.Value);
                    }

                    using (SqliteDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            transactions.Add(new Transaction
                            {
                                Id = reader.GetInt32(0),
                                CustomerId = reader.GetInt32(1),
                                IsDebt = reader.GetInt32(2) == 1,
                                Amount = reader.GetInt64(3),
                                Date = reader.GetDateTime(4),
                                DueDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                                Note = reader.IsDBNull(6) ? "" : reader.GetString(6)
                            });
                        }
                    }
                }
            }

            return transactions;
        }

        private static Customer ReadCustomer(SqliteDataReader reader)
        {
            return new Customer
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Phone = reader.IsDBNull(2) ? "" : reader.GetString(2),
                Notes = reader.IsDBNull(3) ? "" : reader.GetString(3)
            };
        }

        // Empty text is saved as NULL
        private static object DbValue(string text)
        {
            return string.IsNullOrWhiteSpace(text) ? DBNull.Value : text.Trim();
        }
    }
}
