using System;

namespace VentasDashboard
{
    internal static class ImporteEnLetras
    {
        private static readonly string[] MenoresDeTreinta =
        {
            "cero", "un", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve",
            "diez", "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete",
            "dieciocho", "diecinueve", "veinte", "veintiún", "veintidós", "veintitrés",
            "veinticuatro", "veinticinco", "veintiséis", "veintisiete", "veintiocho", "veintinueve"
        };
        private static readonly string[] Decenas = { "", "", "", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa" };
        private static readonly string[] Centenas = { "", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos" };

        internal static string Soles(decimal total)
        {
            int unidades = (int)decimal.Truncate(total);
            int centimos = (int)((total - unidades) * 100);
            string moneda = unidades == 1 ? "sol" : unidades > 0 && unidades % 1000000 == 0 ? "de soles" : "soles";
            return $"{Entero(unidades)} con {centimos:00}/100 {moneda}";
        }

        private static string Entero(int numero)
        {
            if (numero < 30)
                return MenoresDeTreinta[numero];
            if (numero < 100)
                return Decenas[numero / 10] + (numero % 10 == 0 ? "" : " y " + Entero(numero % 10));
            if (numero == 100)
                return "cien";
            if (numero < 1000)
                return Centenas[numero / 100] + Resto(numero % 100);
            if (numero < 1000000)
                return (numero / 1000 == 1 ? "mil" : Entero(numero / 1000) + " mil") + Resto(numero % 1000);

            int millones = numero / 1000000;
            return (millones == 1 ? "un millón" : Entero(millones) + " millones") + Resto(numero % 1000000);
        }

        private static string Resto(int numero)
        {
            return numero == 0 ? "" : " " + Entero(numero);
        }
    }
}
