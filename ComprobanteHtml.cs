using System;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using QRCoder;

namespace VentasDashboard
{
    internal static class ComprobanteHtml
    {
        private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-PE");

        internal static void Abrir(DataTable detalle)
        {
            string html = Crear(detalle);
            string carpeta = Path.Combine(Path.GetTempPath(), "SYNKAT", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(carpeta);
            string ruta = Path.Combine(carpeta, "comprobante-" + ((int)detalle.Rows[0]["ID"]).ToString(Cultura) + ".html");
            File.WriteAllText(ruta, html, Encoding.UTF8);
            Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true });
        }

        internal static string Crear(DataTable detalle)
        {
            if (detalle.Rows.Count == 0)
                throw new InvalidOperationException("No se encontró el detalle del comprobante.");

            DataRow venta = detalle.Rows[0];
            string tipo = Escapar(venta["TIPO_COMPROBANTE"]);
            string serie = (tipo == "Factura" ? "F001-" : "B001-")
                + ((int)venta["ID"]).ToString("D8", CultureInfo.InvariantCulture);
            string verificacion = "https://crubendeniss.github.io/VentasDashboard/verificar.html?serie=" + serie;
            string qr;
            using (var generador = new QRCodeGenerator())
            using (var datosQr = generador.CreateQrCode(verificacion, QRCodeGenerator.ECCLevel.M))
            using (var imagen = new PngByteQRCode(datosQr))
                qr = Convert.ToBase64String(imagen.GetGraphic(5));
            string fecha = ((DateTime)venta["FECHA"]).ToString("dd/MM/yyyy HH:mm", Cultura);
            var lineas = new StringBuilder();
            foreach (DataRow fila in detalle.Rows)
            {
                lineas.AppendLine($@"<tr><td>{Escapar(fila["PRODUCTO"])}</td>
<td>{Escapar(fila["CODIGO_LOTE"])}</td><td>{Escapar(fila["CANTIDAD"])}</td>
<td>{Moneda(fila["PRECIO_UNITARIO"])}</td><td>{Moneda(fila["IMPORTE"])}</td></tr>");
            }

            return $@"<!doctype html>
<html lang=""es"">
<head><meta charset=""utf-8""><title>{tipo} {serie} · SYNKAT</title>
<style>
body {{ font: 16px Segoe UI, sans-serif; color: #172033; margin: 2rem auto; padding: 0 1rem; max-width: 800px; }}
h1 {{ margin: .25rem 0; }}
header {{ display: flex; justify-content: space-between; gap: 1rem; }}
.identificador {{ padding: .8rem 1rem; border: 1px solid #35639b; text-align: center; }}
.verificacion {{ display: flex; align-items: center; gap: 1rem; break-inside: avoid; }}
.verificacion img {{ width: 110px; height: 110px; }}
@page {{ margin: 15mm; }}
header {{ border-bottom: 2px solid #35639b; padding-bottom: 1rem; }}
table {{ width: 100%; border-collapse: collapse; margin-top: 1.25rem; }}
th, td {{ text-align: left; padding: .6rem; border-bottom: 1px solid #cdd6e2; }}
th {{ background: #edf2f8; }}
.totales {{ margin: 1rem 0 1rem auto; width: 17rem; }}
.totales div {{ display: flex; justify-content: space-between; padding: .3rem; }}
footer {{ margin-top: 1.5rem; font-size: .9rem; }}
@media print {{ button {{ display: none; }} }}
</style></head>
<body>
<header><div><h1>SYNKAT</h1><span>Ventas e inventario</span></div>
<div class=""identificador""><strong>{tipo.ToUpper(Cultura)}</strong><br><strong>{serie}</strong><br>{fecha}</div></header>
<p><strong>Cliente</strong> {Escapar(venta["CLIENTE"])}<br>
<strong>DNI/RUC</strong> {Escapar(venta["DNI"])}<br>
<strong>Dirección</strong> {Escapar(venta["DIRECCION"])}<br>
<strong>Distrito</strong> {Escapar(venta["DISTRITO"])}</p>
<table><thead><tr><th>Producto</th><th>Lote</th><th>Cantidad</th>
<th>Precio unitario</th><th>Importe</th></tr></thead><tbody>{lineas}</tbody></table>
<section class=""totales"">
<div><span>Subtotal (op. gravada)</span><span>{Moneda(venta["SUBTOTAL"])}</span></div>
<div><span>IGV (18 %)</span><span>{Moneda(venta["IGV"])}</span></div>
<div><strong>Total a pagar</strong><strong>{Moneda(venta["TOTAL"])}</strong></div>
</section>
<p><strong>Son</strong> {Escapar(ImporteEnLetras.Soles((decimal)venta["TOTAL"]))}</p>
<div class=""verificacion"">
<img src=""data:image/png;base64,{qr}"" alt=""Código QR del comprobante"">
<a href=""{Escapar(verificacion)}"">Consultar referencia {serie}</a>
</div>
<button type=""button"" onclick=""window.print()"">Imprimir / Guardar como PDF</button>
<footer>Comprobante visual para impresión. Sin emisión tributaria ante SUNAT.</footer>
</body></html>";

        }

        private static string Escapar(object valor)
        {
            return valor == DBNull.Value ? "—" : WebUtility.HtmlEncode(Convert.ToString(valor, Cultura));
        }

        private static string Moneda(object valor)
        {
            return "S/ " + Convert.ToDecimal(valor, Cultura).ToString("N2", Cultura);
        }
    }
}
