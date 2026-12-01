using System;
using System.Data;
using ClosedXML.Excel;

namespace VentasDashboard
{
    internal static class ReporteExcel
    {
        internal static void Guardar(string ruta, DataRow indicadores, DataTable alertas)
        {
            using (var libro = new XLWorkbook())
            {
                var hoja = libro.Worksheets.Add("Resumen ejecutivo");
                var titulo = hoja.Range("A1:G1").Merge();
                titulo.FirstCell().Value = "SYNKAT | Reporte ejecutivo de ventas e inventario";
                Encabezado(titulo, "#16385C");
                hoja.Row(1).Height = 28;
                hoja.Cell("A2").Value = DateTime.Now;
                hoja.Cell("A2").Style.DateFormat.Format = "dd/mm/yyyy hh:mm";

                hoja.Cell("A4").Value = "Indicador";
                hoja.Cell("B4").Value = "Valor";
                Encabezado(hoja.Range("A4:B4"), "#216887");
                string[] llaves = { "ventas", "monto", "ticket", "productos", "unidades", "remate", "vencidas", "contaminadas" };
                string[] nombres =
                {
                    "Ventas realizadas", "Monto vendido", "Ticket promedio", "Productos",
                    "Unidades en stock", "Unidades por vencer", "Unidades vencidas", "Unidades contaminadas"
                };

                for (int i = 0; i < llaves.Length; i++)
                {
                    int fila = i + 5;
                    hoja.Cell(fila, 1).Value = nombres[i];
                    hoja.Cell(fila, 2).Value = Convert.ToDecimal(indicadores[llaves[i]]);
                    hoja.Cell(fila, 2).Style.NumberFormat.Format = i == 1 || i == 2 ? "\"S/ \"#,##0.00" : "#,##0";
                    hoja.Range(fila, 1, fila, 2).Style.Fill.BackgroundColor =
                        XLColor.FromHtml(i % 2 == 0 ? "#E0F0F8" : "#F3F8FC");
                }

                var tituloAlertas = hoja.Range("A14:G14").Merge();
                tituloAlertas.FirstCell().Value = "Alertas por lote";
                Encabezado(tituloAlertas, "#16385C");
                string[] columnas = { "Lote", "Producto", "Vence", "Días para vencer", "Stock", "Estado", "Acción" };
                for (int i = 0; i < columnas.Length; i++)
                    hoja.Cell(15, i + 1).Value = columnas[i];
                Encabezado(hoja.Range("A15:G15"), "#216887");

                int siguiente = 16;
                foreach (DataRow alerta in alertas.Rows)
                {
                    int fila = siguiente++;
                    string estado = Convert.ToString(alerta["ESTADO_ALERTA"]);
                    hoja.Cell(fila, 1).Value = Convert.ToString(alerta["CODIGO_LOTE"]);
                    hoja.Cell(fila, 2).Value = Convert.ToString(alerta["PRODUCTO"]);
                    hoja.Cell(fila, 3).Value = Convert.ToDateTime(alerta["FECHA_VENCIMIENTO"]);
                    hoja.Cell(fila, 3).Style.DateFormat.Format = "dd/mm/yyyy";
                    hoja.Cell(fila, 4).Value = Convert.ToInt32(alerta["DIAS_PARA_VENCER"]);
                    hoja.Cell(fila, 5).Value = Convert.ToInt32(alerta["STOCK_LOTE"]);
                    hoja.Cell(fila, 6).Value = estado;
                    hoja.Cell(fila, 7).Value = Convert.ToString(alerta["ACCION"]);
                    hoja.Range(fila, 1, fila, 7).Style.Fill.BackgroundColor = ColorAlerta(estado);
                }

                if (siguiente == 16)
                    hoja.Cell("A16").Value = "Sin alertas";
                else
                    hoja.Range(15, 1, siguiente - 1, 7).SetAutoFilter();

                double[] anchos = { 28, 42, 16, 20, 12, 19, 36 };
                for (int i = 0; i < anchos.Length; i++)
                    hoja.Column(i + 1).Width = anchos[i];
                hoja.Column(2).Style.Alignment.WrapText = true;
                hoja.Column(7).Style.Alignment.WrapText = true;
                if (siguiente > 16)
                    hoja.Rows(16, siguiente - 1).AdjustToContents();
                libro.SaveAs(ruta);
            }
        }

        private static void Encabezado(IXLRange rango, string color)
        {
            rango.Style.Fill.BackgroundColor = XLColor.FromHtml(color);
            rango.Style.Font.FontColor = XLColor.White;
            rango.Style.Font.Bold = true;
            rango.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        private static XLColor ColorAlerta(string estado)
        {
            switch (estado)
            {
                case "VENCIDO":
                case "CONTAMINADO": return XLColor.FromHtml("#FFDDE0");
                case "CRITICO": return XLColor.FromHtml("#FFDAA6");
                case "POR VENCER": return XLColor.FromHtml("#FFF9C4");
                default: return XLColor.FromHtml("#F3F8FC");
            }
        }
    }
}
