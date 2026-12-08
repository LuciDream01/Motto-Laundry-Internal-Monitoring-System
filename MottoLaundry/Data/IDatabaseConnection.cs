using Microsoft.Data.SqlClient;

namespace MottoLaundry.Data
{
    public interface IDatabaseConnection
    {
        SqlConnection CreateConnection();
    }
}