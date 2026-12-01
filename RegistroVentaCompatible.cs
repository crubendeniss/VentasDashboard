namespace VentasDashboard
{
    internal static class RegistroVentaCompatible
    {
        // Equivalente al registro habitual para el esquema que no almacena el identificador de solicitud.
        internal const string Sql = @"
            SET NOCOUNT ON;
            SET ANSI_NULLS ON;
            SET QUOTED_IDENTIFIER ON;
            SET XACT_ABORT ON;

            IF ISNULL(@CANTIDAD, 0) <= 0 OR ISNULL(@PRECIO_ESPERADO, 0) <= 0
               OR ISNULL(@COMPROBANTE, '') NOT IN ('Boleta', 'Factura')
                THROW 50002, N'Revisa la cantidad, el precio y el comprobante.', 1;

            BEGIN TRY
                BEGIN TRANSACTION;

                -- Mantiene el mismo orden de bloqueos que el procedimiento existente.
                DECLARE @VENTA_ID int;
                SELECT @VENTA_ID = ISNULL(MAX(ID), 0) + 1
                FROM dbo.VENTA WITH (TABLOCKX, HOLDLOCK);

                IF NOT EXISTS (SELECT 1 FROM dbo.CLIENTE WHERE ID = @CLIENTE_ID)
                   OR NOT EXISTS (SELECT 1 FROM dbo.USUARIO WHERE ID = @USUARIO_ID)
                   OR NOT EXISTS (SELECT 1 FROM dbo.TIPO_PAGO WHERE ID = @TIPO_PAGO_ID)
                    THROW 50003, N'El cliente, vendedor o medio de pago ya no está disponible.', 1;

                DECLARE @AHORA datetime = GETDATE(), @PRODUCTO_ID int, @PRECIO decimal(10, 2);
                DECLARE @HOY date = CAST(@AHORA AS date);
                SELECT @PRODUCTO_ID = L.PRODUCTO_ID, @PRECIO = P.PRECIO
                FROM dbo.LOTE L WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.PRODUCTO P WITH (UPDLOCK, HOLDLOCK) ON P.ID = L.PRODUCTO_ID
                WHERE L.ID = @LOTE_ID AND L.ESTADO = 'ACTIVO'
                  AND @HOY BETWEEN L.FECHA_PRODUCCION AND L.FECHA_VENCIMIENTO
                  AND L.STOCK_LOTE >= @CANTIDAD;

                IF @PRODUCTO_ID IS NULL
                    THROW 50004, N'El lote ya no está disponible o tiene stock insuficiente.', 1;
                IF @PRECIO <> @PRECIO_ESPERADO
                    THROW 50005, N'El precio cambió. Vuelve a abrir Nueva venta para ver el precio vigente.', 1;
                IF @PRECIO * @CANTIDAD > 99999999.99
                    THROW 50006, N'El importe supera el límite permitido.', 1;

                DECLARE @TOTAL decimal(10, 2) = @PRECIO * @CANTIDAD;
                DECLARE @BASE decimal(10, 2) = ROUND(@TOTAL / 1.18, 2);

                UPDATE dbo.PRODUCTO SET STOCK = STOCK - @CANTIDAD
                WHERE ID = @PRODUCTO_ID AND STOCK >= @CANTIDAD;
                IF @@ROWCOUNT <> 1
                    THROW 50007, N'El stock total del producto es insuficiente.', 1;

                UPDATE dbo.LOTE SET STOCK_LOTE = STOCK_LOTE - @CANTIDAD WHERE ID = @LOTE_ID;

                INSERT INTO dbo.VENTA
                    (ID, FECHA, CLIENTE_ID, TOTAL, USUARIO_ID, SUBTOTAL, IGV, TIPO_COMPROBANTE, TIPO_PAGO_ID)
                VALUES
                    (@VENTA_ID, @AHORA, @CLIENTE_ID, @TOTAL, @USUARIO_ID, @BASE,
                     @TOTAL - @BASE, @COMPROBANTE, @TIPO_PAGO_ID);

                INSERT INTO dbo.DETALLE_VENTA (VENTA_ID, LOTE_ID, CANTIDAD, PRECIO_UNITARIO)
                VALUES (@VENTA_ID, @LOTE_ID, @CANTIDAD, @PRECIO);

                COMMIT;
                SELECT @VENTA_ID;
            END TRY
            BEGIN CATCH
                IF XACT_STATE() <> 0 ROLLBACK;
                THROW;
            END CATCH;";
    }
}
