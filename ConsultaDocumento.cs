using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace VentasDashboard
{
    internal static class ConsultaDocumento
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        internal static bool Valido(string numero)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(numero, @"\A(?:[0-9]{8}|[0-9]{11})\z");
        }

        internal static async Task<(string Nombre, string Direccion)> BuscarAsync(string numero)
        {
            string token = Environment.GetEnvironmentVariable("CHANTA_DNI_TOKEN");
            if (string.IsNullOrWhiteSpace(token))
                throw new InvalidOperationException("Falta configurar CHANTA_DNI_TOKEN.");

            bool esRuc = numero.Length == 11;
            string tipo = esRuc ? "ruc" : "dni";
            using (var solicitud = new HttpRequestMessage(HttpMethod.Get, "https://api.endpoint.pe/v1/" + tipo + "/" + numero))
            {
                solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
                using (var respuesta = await Http.SendAsync(solicitud).ConfigureAwait(false))
                {
                    respuesta.EnsureSuccessStatusCode();
                    string json = await respuesta.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var raiz = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                    if (raiz == null || !raiz.TryGetValue("data", out object objeto)
                        || !(objeto is Dictionary<string, object> datos))
                        throw new InvalidOperationException("El proveedor no devolvió datos.");

                    string nombre = Leer(datos, esRuc ? "razon_social" : "nombre_completo");
                    if (string.IsNullOrWhiteSpace(nombre) && !esRuc)
                    {
                        nombre = string.Join(" ", Leer(datos, "nombres"), Leer(datos, "apellido_paterno"),
                            Leer(datos, "apellido_materno")).Trim();
                    }
                    if (string.IsNullOrWhiteSpace(nombre))
                        throw new InvalidOperationException("El proveedor no devolvió un nombre.");

                    return (nombre, esRuc ? Leer(datos, "direccion") : "");
                }
            }
        }

        private static string Leer(Dictionary<string, object> datos, string clave)
        {
            return datos.TryGetValue(clave, out object valor) ? (valor as string ?? "").Trim() : "";
        }
    }
}
