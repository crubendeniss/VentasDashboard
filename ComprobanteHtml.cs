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
            string tipo = Convert.ToString(venta["TIPO_COMPROBANTE"], Cultura);
            string serie = (tipo == "Factura" ? "F001-" : "B001-")
                + ((int)venta["ID"]).ToString("D8", CultureInfo.InvariantCulture);
            string fecha = ((DateTime)venta["FECHA"]).ToString("dd/MM/yyyy HH:mm", Cultura);
            string verificacion = UrlVerificacion(venta, tipo, serie, fecha);
            string qr;
            using (var generador = new QRCodeGenerator())
            using (var datosQr = generador.CreateQrCode(verificacion, QRCodeGenerator.ECCLevel.M))
            using (var imagen = new PngByteQRCode(datosQr))
                qr = Convert.ToBase64String(imagen.GetGraphic(5));
            var lineas = new StringBuilder();
            foreach (DataRow fila in detalle.Rows)
            {
                lineas.AppendLine($@"<tr><td colspan=""2"" class=""producto"">{Escapar(fila["PRODUCTO"])}</td></tr>
<tr><td>{Escapar(fila["CANTIDAD"])} × {Moneda(fila["PRECIO_UNITARIO"])}
<span class=""lote""> · {Escapar(fila["CODIGO_LOTE"])}</span></td>
<td class=""monto"">{Moneda(fila["IMPORTE"])}</td></tr>");
            }

            return $@"<!doctype html>
<html lang=""es"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1"">
<meta name=""referrer"" content=""no-referrer"">
<title>{Escapar(tipo)} {serie} · SYNKAT</title>
<style>
* {{ box-sizing: border-box; }}
body {{ margin: 0; padding: 20px 8px; color: #171b20; background: #edf0f3;
       font: 12px/1.4 Consolas, 'Courier New', monospace; }}
.ticket {{ width: 300px; max-width: 100%; margin: 0 auto; padding: 14px 12px; background: white;
           border: 1px solid #a8b1bc; border-block: 2px dashed #a8b1bc;
           overflow-wrap: anywhere; font-variant-numeric: tabular-nums; }}
header {{ text-align: center; }}
h1 {{ font-size: 14px; margin: 0 0 8px; }}
.identificador {{ font-size: 14px; font-weight: bold; }}
.fecha {{ margin: 3px 0 0; }}
.cliente, table, .totales {{ border-top: 1px dashed #5d6570; margin-top: 9px; padding-top: 7px; }}
.cliente p {{ margin: 2px 0; }}
table {{ width: 100%; border-collapse: separate; border-spacing: 0; text-align: left; }}
th, td {{ padding: 2px 0; vertical-align: top; }}
tbody {{ break-inside: avoid; }}
.producto {{ font-weight: bold; padding-top: 5px; }}
.lote {{ font-size: 10px; }}
.monto {{ text-align: right; white-space: nowrap; padding-left: 5px; }}
.totales {{ break-inside: avoid; }}
.totales div {{ display: flex; justify-content: space-between; gap: 4px; margin: 2px 0; }}
.totales div > :last-child {{ white-space: nowrap; }}
.total {{ border-top: 1px solid; padding-top: 4px; font-size: 14px; }}
.letras {{ margin: 6px 0 0; }}
.verificacion {{ margin: 10px 0 0; text-align: center; break-inside: avoid; }}
.verificacion img {{ display: block; width: 45mm; max-width: 100%; height: auto; aspect-ratio: 1; margin: 0 auto 4px; }}
.verificacion a {{ color: inherit; }}
footer {{ text-align: center; margin-top: 8px; font-size: 10px; }}
.acciones {{ width: 300px; max-width: 100%; margin: 12px auto 0; text-align: center; }}
button {{ width: 100%; border: 0; border-radius: 4px; padding: 9px 4px; background: #153b61; color: white;
          font: 600 13px system-ui, sans-serif; cursor: pointer; }}
@page {{ margin: 2mm; }}
@media print {{
  body {{ margin: 0; padding: 0; background: white; color: black; }}
  .ticket {{ width: 76mm; margin: 0 auto; padding: 1mm; border: 0; }}
  .acciones {{ display: none; }}
}}
</style>
<style id=""papel-termico""></style></head>
<body>
<main class=""ticket"">
<header>
<h1>SYNKAT - VENTAS E INVENTARIO</h1>
<div class=""identificador"">{Escapar(tipo.ToUpper(Cultura))} {serie}</div>
<p class=""fecha"">{fecha}</p>
</header>
<section class=""cliente"" aria-label=""Datos del cliente"">
<p><strong>Cliente</strong> {Escapar(venta["CLIENTE"])}</p>
<p><strong>DNI/RUC</strong> {Escapar(venta["DNI"])}</p>
<p><strong>Dirección</strong> {Escapar(venta["DIRECCION"])}</p>
<p><strong>Distrito</strong> {Escapar(venta["DISTRITO"])}</p>
</section>
<table aria-label=""Productos vendidos""><thead><tr><th scope=""col"">Producto / Cant. × P. Unit.</th>
<th scope=""col"" class=""monto"">Importe</th></tr></thead><tbody>{lineas}</tbody></table>
<section class=""totales"" aria-label=""Totales"">
<div><span>Subtotal (op. gravada)</span><span>{Moneda(venta["SUBTOTAL"])}</span></div>
<div><span>IGV (18 %)</span><span>{Moneda(venta["IGV"])}</span></div>
<div class=""total""><strong>Total a pagar</strong><strong>{Moneda(venta["TOTAL"])}</strong></div>
<p class=""letras""><strong>Son</strong> {Escapar(ImporteEnLetras.Soles((decimal)venta["TOTAL"]))}</p>
</section>
<div class=""verificacion"">
<img src=""data:image/png;base64,{qr}"" alt=""Código QR del comprobante"">
<a href=""{Escapar(verificacion)}"">Consultar ficha del comprobante</a>
</div>
<footer>Comprobante visual para impresión. Sin emisión tributaria ante SUNAT.</footer>
</main>
<div class=""acciones"">
<button type=""button"" onclick=""window.print()"">Imprimir / Guardar como PDF</button>
<p>Para imprimir en rollo, usa papel de 80 mm y escala al 100 %.</p>
</div>
<script>
function ajustarPapelTermico() {{
    const ticket = document.querySelector('.ticket');
    const altoMm = Math.ceil(ticket.getBoundingClientRect().height * 25.4 / 96) + 8;
    document.getElementById('papel-termico').textContent =
        '@page {{ size: 80mm ' + altoMm + 'mm; margin: 2mm; }}';
}}
window.addEventListener('load', ajustarPapelTermico);
window.addEventListener('beforeprint', ajustarPapelTermico);
</script>
</body></html>";
        }

        private static string UrlVerificacion(DataRow venta, string tipo, string serie, string fecha)
        {
            string[] parametros =
            {
                "tipo=" + Uri.EscapeDataString(tipo),
                "numero=" + Uri.EscapeDataString(serie),
                "fecha=" + Uri.EscapeDataString(fecha),
                "cliente=" + Uri.EscapeDataString(Convert.ToString(venta["CLIENTE"], Cultura)),
                "doc=" + Uri.EscapeDataString(Convert.ToString(venta["DNI"], Cultura)),
                "subtotal=" + ImporteUrl(venta["SUBTOTAL"]),
                "igv=" + ImporteUrl(venta["IGV"]),
                "total=" + ImporteUrl(venta["TOTAL"])
            };
            return "https://crubendeniss.github.io/VentasDashboard/verificar.html?" + string.Join("&", parametros);
        }

        private static string ImporteUrl(object valor)
        {
            return Convert.ToDecimal(valor, Cultura).ToString("0.00", CultureInfo.InvariantCulture);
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
