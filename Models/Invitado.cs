using System;

namespace OakAcreditacion.Models;

public sealed class Invitado
{
    public string Nombre { get; set; } = string.Empty;

    public string Apellido { get; set; } = string.Empty;

    public string Rut { get; set; } = string.Empty;

    public string Universidad { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool Acreditado { get; set; }

    public DateTime? FechaAcreditacion { get; set; }

    public string NombreCompleto
    {
        get { return $"{Nombre} {Apellido}".Trim(); }
    }
}