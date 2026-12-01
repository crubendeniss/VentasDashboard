using System;
using System.Data;
using System.Data.SqlClient;

namespace VentasDashboard
{
    public class DashboardDatos
    {
        private DataTable Consultar(string sql)
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            using (SqlDataAdapter da = new SqlDataAdapter(sql, cn))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        internal DataTable Clientes()
        {
            return Consultar("SELECT ID, DNI, NOMBRE FROM dbo.CLIENTE ORDER BY ID;");
        }

        internal bool ExisteCliente(string documento)
        {
            const string sql = "SELECT TOP (1) 1 FROM dbo.CLIENTE WHERE LTRIM(RTRIM(DNI)) = @Documento;";
            using (var conexion = Conexion.ObtenerConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.Parameters.Add("@Documento", SqlDbType.VarChar, 11).Value = documento;
                conexion.Open();
                return comando.ExecuteScalar() != null;
            }
        }

        internal string RespaldarBase()
        {
            const string sql = @"
                DECLARE @Carpeta nvarchar(4000) =
                    CONVERT(nvarchar(4000), SERVERPROPERTY('InstanceDefaultBackupPath'));
                IF NULLIF(@Carpeta, N'') IS NULL
                    THROW 50009, N'SQL Server no informó su carpeta predeterminada de respaldos.', 1;

                DECLARE @Separador nchar(1) =
                    CASE WHEN LEFT(@Carpeta, 1) = N'/' THEN N'/' ELSE NCHAR(92) END;
                DECLARE @Ruta nvarchar(4000) = @Carpeta +
                    CASE WHEN RIGHT(@Carpeta, 1) IN (N'/', NCHAR(92)) THEN N'' ELSE @Separador END
                    + N'BD_VENTAS_' + REPLACE(REPLACE(CONVERT(nvarchar(19), SYSDATETIME(), 126), N':', N''), N'-', N'')
                    + N'_' + CONVERT(nvarchar(36), NEWID()) + N'.bak';

                BACKUP DATABASE [BD_VENTAS] TO DISK = @Ruta WITH COPY_ONLY, CHECKSUM;
                SELECT @Ruta;";

            using (var conexion = Conexion.ObtenerConexion())
            using (var comando = new SqlCommand(sql, conexion))
            {
                comando.CommandTimeout = 0;
                conexion.Open();
                return (string)comando.ExecuteScalar();
            }
        }

        internal DataTable Distritos()
        {
            return Consultar(@"SELECT D.ID, CONCAT(D.NOMBRE, ' - ', P.NOMBRE) AS NOMBRE
                               FROM dbo.DISTRITO D
                               JOIN dbo.PROVINCIA P ON P.ID = D.PROVINCIA_ID
                               ORDER BY D.NOMBRE, P.NOMBRE, D.ID;");
        }

        internal int RegistrarCliente(string documento, string nombre, string telefono,
            string direccion, int distritoId)
        {
            // El bloqueo protege la validación y la asignación del ID en la misma transacción.
            const string sql = @"
                IF EXISTS (SELECT 1 FROM dbo.CLIENTE WITH (TABLOCKX, HOLDLOCK)
                           WHERE LTRIM(RTRIM(DNI)) = @Documento)
                    THROW 50008, N'Ya existe un cliente con ese DNI o RUC.', 1;

                DECLARE @Id INT = (SELECT ISNULL(MAX(ID), 0) + 1 FROM dbo.CLIENTE);
                INSERT INTO dbo.CLIENTE (ID, DNI, NOMBRE, TELEFONO, DIRECCION, DISTRITO_ID)
                VALUES (@Id, @Documento, @Nombre, @Telefono, @Direccion, @DistritoId);
                SELECT @Id;";

            using (var conexion = Conexion.ObtenerConexion())
            {
                conexion.Open();
                using (var transaccion = conexion.BeginTransaction())
                using (var comando = new SqlCommand(sql, conexion, transaccion))
                {
                    comando.Parameters.Add("@Documento", SqlDbType.VarChar, 11).Value = documento;
                    comando.Parameters.Add("@Nombre", SqlDbType.VarChar, 100).Value = nombre;
                    comando.Parameters.Add("@Telefono", SqlDbType.VarChar, 15).Value = telefono;
                    comando.Parameters.Add("@Direccion", SqlDbType.VarChar, 150).Value = direccion;
                    comando.Parameters.Add("@DistritoId", SqlDbType.Int).Value = distritoId;
                    int id = (int)comando.ExecuteScalar();
                    transaccion.Commit();
                    return id;
                }
            }
        }

        internal DataTable DatosComprobante(int ventaId)
        {
            const string sql = @"
                SELECT V.ID, V.FECHA, V.TIPO_COMPROBANTE, V.SUBTOTAL, V.IGV, V.TOTAL,
                       C.DNI, C.NOMBRE AS CLIENTE, C.DIRECCION, D.NOMBRE AS DISTRITO,
                       P.NOMBRE AS PRODUCTO, L.CODIGO_LOTE, DV.CANTIDAD,
                       DV.PRECIO_UNITARIO, DV.SUBTOTAL AS IMPORTE
                FROM dbo.VENTA V
                JOIN dbo.CLIENTE C ON C.ID = V.CLIENTE_ID
                LEFT JOIN dbo.DISTRITO D ON D.ID = C.DISTRITO_ID
                JOIN dbo.DETALLE_VENTA DV ON DV.VENTA_ID = V.ID
                JOIN dbo.LOTE L ON L.ID = DV.LOTE_ID
                JOIN dbo.PRODUCTO P ON P.ID = L.PRODUCTO_ID
                WHERE V.ID = @VentaId
                ORDER BY DV.ID;";

            using (var conexion = Conexion.ObtenerConexion())
            using (var adaptador = new SqlDataAdapter(sql, conexion))
            {
                adaptador.SelectCommand.Parameters.Add("@VentaId", SqlDbType.Int).Value = ventaId;
                var detalle = new DataTable();
                adaptador.Fill(detalle);
                return detalle;
            }
        }

        internal DataSet CatalogosVenta()
        {
            const string sql = @"
                SELECT ID, DNI, NOMBRE FROM dbo.CLIENTE ORDER BY ID;
                SELECT ID, NOMBRE FROM dbo.USUARIO ORDER BY NOMBRE, ID;
                SELECT ID, NOMBRE FROM dbo.TIPO_PAGO ORDER BY ID;

                DECLARE @HOY DATE = CAST(GETDATE() AS DATE);

                SELECT L.ID, P.ID AS PRODUCTO_ID, P.NOMBRE AS PRODUCTO,
                       P.PRECIO, L.STOCK_LOTE, L.FECHA_VENCIMIENTO AS VENCE, L.CODIGO_LOTE,
                       CONCAT(L.CODIGO_LOTE, ' | Stock: ', L.STOCK_LOTE,
                              ' | Vence: ',
                              CONVERT(CHAR(10), L.FECHA_VENCIMIENTO, 103)) AS ETIQUETA
                FROM dbo.LOTE L
                JOIN dbo.PRODUCTO P ON P.ID = L.PRODUCTO_ID
                WHERE L.ESTADO = 'ACTIVO'
                  AND @HOY BETWEEN L.FECHA_PRODUCCION AND L.FECHA_VENCIMIENTO
                  AND L.STOCK_LOTE > 0
                  AND P.STOCK > 0
                  AND P.PRECIO > 0
                ORDER BY P.NOMBRE, L.FECHA_VENCIMIENTO, L.ID;";

            using (var conexion = Conexion.ObtenerConexion())
            using (var adaptador = new SqlDataAdapter(sql, conexion))
            {
                var resultado = new DataSet();
                adaptador.Fill(resultado);
                return resultado;
            }
        }

        internal int RegistrarVenta(Guid solicitudId, int clienteId, int usuarioId,
            int pagoId, string comprobante, int loteId, int cantidad, decimal precio, out bool permiteReintento)
        {
            // Hasta ejecutar el comando de escritura, cualquier error permite volver a intentar.
            permiteReintento = true;
            using (var conexion = Conexion.ObtenerConexion())
            using (var comando = conexion.CreateCommand())
            {
                conexion.Open();

                // Comprobar el esquema en un comando separado evita que SQL Server compile
                // referencias a columnas ausentes antes de evaluar una condición.
                comando.CommandText = @"
                    SELECT CAST(CASE WHEN COL_LENGTH('dbo.VENTA', 'SOLICITUD_ID') IS NULL
                                     THEN 0 ELSE 1 END AS bit) AS UsaSolicitud,
                           (SELECT TOP (1) Nombre
                            FROM (VALUES ('ID'), ('FECHA'), ('CLIENTE_ID'), ('TOTAL'), ('USUARIO_ID'),
                                         ('SUBTOTAL'), ('IGV'), ('TIPO_COMPROBANTE'), ('TIPO_PAGO_ID')) C(Nombre)
                            WHERE COL_LENGTH('dbo.VENTA', Nombre) IS NULL
                            ORDER BY Nombre) AS ColumnaFaltante;";
                bool usaSolicitud;
                using (var esquema = comando.ExecuteReader())
                {
                    esquema.Read();
                    usaSolicitud = esquema.GetBoolean(0);
                    if (!esquema.IsDBNull(1))
                        throw new InvalidOperationException("Falta la columna dbo.VENTA." + esquema.GetString(1)
                            + ". Conecta la aplicación al esquema completo de ventas.");
                }

                comando.CommandText = usaSolicitud ? "dbo.SP_REGISTRAR_VENTA" : RegistroVentaCompatible.Sql;
                comando.CommandType = usaSolicitud ? CommandType.StoredProcedure : CommandType.Text;
                if (usaSolicitud)
                    comando.Parameters.Add("@SOLICITUD_ID", SqlDbType.UniqueIdentifier).Value = solicitudId;
                comando.Parameters.Add("@CLIENTE_ID", SqlDbType.Int).Value = clienteId;
                comando.Parameters.Add("@USUARIO_ID", SqlDbType.Int).Value = usuarioId;
                comando.Parameters.Add("@TIPO_PAGO_ID", SqlDbType.Int).Value = pagoId;
                comando.Parameters.Add("@COMPROBANTE", SqlDbType.VarChar, 20).Value = comprobante;
                comando.Parameters.Add("@LOTE_ID", SqlDbType.Int).Value = loteId;
                comando.Parameters.Add("@CANTIDAD", SqlDbType.Int).Value = cantidad;

                var precioEsperado = comando.Parameters.Add("@PRECIO_ESPERADO", SqlDbType.Decimal);
                precioEsperado.Precision = 10;
                precioEsperado.Scale = 2;
                precioEsperado.Value = precio;

                permiteReintento = usaSolicitud;
                return (int)comando.ExecuteScalar();
            }
        }

        public DataRow Indicadores()
        {
            string sql = @"SELECT
                               (SELECT COUNT(*) FROM VENTA)              AS ventas,
                               (SELECT ISNULL(SUM(TOTAL), 0) FROM VENTA) AS monto,
                               (SELECT ISNULL(AVG(TOTAL), 0) FROM VENTA) AS ticket,
                               i.TOTAL_PRODUCTOS                         AS productos,
                               i.TOTAL_UNIDADES                          AS unidades,
                               i.UNIDADES_PARA_REMATAR                   AS remate,
                               i.UNIDADES_VENCIDAS                       AS vencidas,
                               i.UNIDADES_CONTAMINADAS                   AS contaminadas
                           FROM VW_INDICADOR_PRODUCTOS i";
            return Consultar(sql).Rows[0];
        }

        public DataTable VentasPorDia()
        {
            return Consultar(@"SELECT CONVERT(CHAR(5), d.dia, 103) AS etiqueta,
                                      d.monto AS valor
                               FROM (SELECT CAST(FECHA AS DATE) AS dia, SUM(TOTAL) AS monto
                                     FROM VENTA
                                     GROUP BY CAST(FECHA AS DATE)) d
                               ORDER BY d.dia");
        }

        public DataTable VentasPorTipoPago()
        {
            return Consultar(@"SELECT TIPO_PAGO AS etiqueta, MONTO AS valor
                               FROM VW_VENTAS_POR_TIPO_PAGO
                               WHERE NRO_VENTAS > 0
                               ORDER BY MONTO DESC");
        }

        public DataTable ConsumoPorDistrito()
        {
            return Consultar(@"SELECT DISTRITO AS etiqueta, UNIDADES AS valor
                               FROM VW_CONSUMO_POR_DISTRITO
                               ORDER BY UNIDADES DESC");
        }

        public DataTable TopProductos()
        {
            return Consultar(@"SELECT TOP 5 p.NOMBRE AS etiqueta, SUM(dv.CANTIDAD) AS valor
                               FROM DETALLE_VENTA dv
                               INNER JOIN LOTE l ON l.ID = dv.LOTE_ID
                               INNER JOIN PRODUCTO p ON p.ID = l.PRODUCTO_ID
                               GROUP BY p.NOMBRE
                               ORDER BY valor DESC");
        }

        public DataTable EstadoInventario()
        {
            return Consultar(@"SELECT ESTADO_ALERTA AS etiqueta, SUM(STOCK_LOTE) AS valor
                               FROM VW_ALERTA_VENCIMIENTO
                               GROUP BY ESTADO_ALERTA
                               HAVING SUM(STOCK_LOTE) > 0");
        }

        public DataTable Alertas()
        {
            return Consultar(@"SELECT CODIGO_LOTE, PRODUCTO, FECHA_VENCIMIENTO,
                                      DIAS_PARA_VENCER, STOCK_LOTE, ESTADO_ALERTA, ACCION
                               FROM VW_ALERTA_VENCIMIENTO
                               WHERE ESTADO_ALERTA <> 'VIGENTE' AND STOCK_LOTE > 0
                               ORDER BY DIAS_PARA_VENCER");
        }
    }
}