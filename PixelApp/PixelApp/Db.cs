
using System.Configuration;
using System.Data.SqlClient;

namespace PixelApp
{
    public static class Db
    {
        public static SqlConnection GetConnection()
        {
            return new SqlConnection(
                ConfigurationManager.ConnectionStrings["PixelDb"].ConnectionString);
        }
    }
}
