using Microsoft.Data.SqlClient;

namespace MottoLaundry.Data
{
    public class DatabaseConnection
    {
        private static readonly string connectionString =
            @"Server=(localdb)\MSSQLLocalDB;
              Database=DraftMottoDB;
              Integrated Security=True;
              TrustServerCertificate=True;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}