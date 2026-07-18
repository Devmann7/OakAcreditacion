using System.Text.RegularExpressions;

namespace OakAcreditacion.Services;

public static class RutService
{
    public static string Normalizar(string? rut)
    {
        if (string.IsNullOrWhiteSpace(rut))
        {
            return string.Empty;
        }

        string limpio = Regex.Replace(
            rut.ToUpperInvariant(),
            @"[^0-9K]",
            string.Empty
        );

        if (limpio.Length < 2)
        {
            return string.Empty;
        }

        string cuerpo = limpio[..^1].TrimStart('0');
        char dv = limpio[^1];

        if (string.IsNullOrWhiteSpace(cuerpo))
        {
            cuerpo = "0";
        }

        return $"{cuerpo}-{dv}";
    }

    public static bool EsValido(string? rut)
    {
        string normalizado = Normalizar(rut);
        string[] partes = normalizado.Split('-');

        if (
            partes.Length != 2 ||
            !int.TryParse(partes[0], out int cuerpo) ||
            partes[1].Length != 1
        )
        {
            return false;
        }

        return CalcularDv(cuerpo) == partes[1][0];
    }

    private static char CalcularDv(int cuerpo)
    {
        int suma = 0;
        int multiplicador = 2;

        while (cuerpo > 0)
        {
            suma += cuerpo % 10 * multiplicador;
            cuerpo /= 10;

            multiplicador++;

            if (multiplicador > 7)
            {
                multiplicador = 2;
            }
        }

        int resultado = 11 - suma % 11;

        return resultado switch
        {
            11 => '0',
            10 => 'K',
            _ => resultado.ToString()[0]
        };
    }
}