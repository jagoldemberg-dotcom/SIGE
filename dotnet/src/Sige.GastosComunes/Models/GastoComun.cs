namespace Sige.GastosComunes.Models;

public class GastoComun
{
    public int Id { get; set; }
    public int DepartamentoId { get; set; }
    public string Periodo { get; set; } = string.Empty; // Ej: "2026-11"
    public decimal PorcentajeProrrateo { get; set; }
    public decimal MontoAsignado { get; set; }
    public string Estado { get; set; } = "Pendiente"; // Pendiente, Pagado, Moroso
    public DateTime FechaVencimiento { get; set; }
}