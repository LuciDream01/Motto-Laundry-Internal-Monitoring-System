using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using MottoLaundry.Data;

namespace MottoLaundry.Services
{
    public class AccountLoginResult
    {
        public int AccountID { get; set; }
        public string Username { get; set; } = "";
        public int DepartmentID { get; set; }
    }

    public class AuthenticationService
    {
        private readonly IDatabaseConnection _database;

        private const int Iterations = 600000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        public AuthenticationService(IDatabaseConnection database)
        {
            _database = database;
        }

        public async Task<AccountLoginResult?> AuthenticateAsync(
            string username,
            string password)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrEmpty(password))
            {
                return null;
            }

            const string query = @"
                SELECT
                    AccountID,
                    Username,
                    PasswordHash,
                    DepartmentID
                FROM Account
                WHERE Username = @Username;";

            using var connection =
                _database.CreateConnection();

            await connection.OpenAsync();

            using var command =
                new SqlCommand(query, connection);

            command.Parameters.Add(
                "@Username",
                SqlDbType.VarChar,
                50).Value = username.Trim();

            int accountID;
            string storedUsername;
            string storedPassword;
            int departmentID;

            using (var reader = await command.ExecuteReaderAsync())
            {
                if (!await reader.ReadAsync())
                {
                    return null;
                }

                accountID = reader.GetInt32(
                    reader.GetOrdinal("AccountID"));

                storedUsername = reader.GetString(
                    reader.GetOrdinal("Username"));

                storedPassword = reader.GetString(
                    reader.GetOrdinal("PasswordHash"));

                departmentID = reader.GetInt32(
                    reader.GetOrdinal("DepartmentID"));
            }

            bool isValid;
            bool isLegacyPassword = !storedPassword.StartsWith(
                "PBKDF2$",
                StringComparison.Ordinal);

            if (isLegacyPassword)
            {
                // Compatibility with existing plaintext passwords.
                // These are upgraded after successful verification.
                byte[] enteredBytes =
                    Encoding.UTF8.GetBytes(password);

                byte[] storedBytes =
                    Encoding.UTF8.GetBytes(storedPassword);

                isValid =
                    enteredBytes.Length == storedBytes.Length &&
                    CryptographicOperations.FixedTimeEquals(
                        enteredBytes,
                        storedBytes);
            }
            else
            {
                isValid = VerifyPassword(
                    password,
                    storedPassword);
            }

            if (!isValid)
            {
                return null;
            }

            // Upgrade a legacy plaintext password to a secure hash
            // after successful authentication.
            if (isLegacyPassword)
            {
                string newHash = HashPassword(password);

                const string updateQuery = @"
                    UPDATE Account
                    SET PasswordHash = @NewHash
                    WHERE AccountID = @AccountID
                      AND PasswordHash = @OldHash;";

                using var updateCommand =
                    new SqlCommand(updateQuery, connection);

                updateCommand.Parameters.Add(
                    "@NewHash",
                    SqlDbType.VarChar,
                    255).Value = newHash;

                updateCommand.Parameters.Add(
                    "@OldHash",
                    SqlDbType.VarChar,
                    255).Value = storedPassword;

                updateCommand.Parameters.Add(
                    "@AccountID",
                    SqlDbType.Int).Value = accountID;

                int rowsAffected =
                    await updateCommand.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    // Password was modified by another operation.
                    // Require the user to authenticate again.
                    return null;
                }
            }

            return new AccountLoginResult
            {
                AccountID = accountID,
                Username = storedUsername,
                DepartmentID = departmentID
            };
        }

        private static string HashPassword(string password)
        {
            byte[] salt =
                RandomNumberGenerator.GetBytes(SaltSize);

            byte[] hash =
                Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    Iterations,
                    HashAlgorithmName.SHA256,
                    HashSize);

            return
                $"PBKDF2${Iterations}$" +
                $"{Convert.ToBase64String(salt)}$" +
                $"{Convert.ToBase64String(hash)}";
        }

        private static bool VerifyPassword(
            string password,
            string storedHash)
        {
            string[] parts = storedHash.Split('$');

            if (parts.Length != 4 ||
                parts[0] != "PBKDF2")
            {
                return false;
            }

            if (!int.TryParse(
                    parts[1],
                    out int iterations))
            {
                return false;
            }

            // Reject unsupported or excessively expensive
            // iteration counts.
            if (iterations < 100000 ||
                iterations > 1000000)
            {
                return false;
            }

            try
            {
                byte[] salt =
                    Convert.FromBase64String(parts[2]);

                byte[] expectedHash =
                    Convert.FromBase64String(parts[3]);

                if (salt.Length != SaltSize ||
                    expectedHash.Length != HashSize)
                {
                    return false;
                }

                byte[] actualHash =
                    Rfc2898DeriveBytes.Pbkdf2(
                        password,
                        salt,
                        iterations,
                        HashAlgorithmName.SHA256,
                        expectedHash.Length);

                return CryptographicOperations.FixedTimeEquals(
                    actualHash,
                    expectedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}