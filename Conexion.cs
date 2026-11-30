using System.Data.SqlClient;

namespace VentasDashboard
{
    public class Conexion
    {
        // Cambia "MSI" por el nombre de tu servidor (el que ves en el Explorador de objetos de SSMS)
        private static string cadena =
            "Data Source=MSI;Initial Catalog=BD_VENTAS;Integrated Security=True;TrustServerCertificate=True";

        public static SqlConnection ObtenerConexion()
        {
            return new SqlConnection(cadena);
        }
    }
}
