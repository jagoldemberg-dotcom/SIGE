namespace Sige.Pagos.Models;

public class Pago
{
    public int Id { get; set; }
    public int GastoComunId { get; set; }
    public int DepartamentoId { get; set; }
    public decimal Monto { get; set; }
    public string MetodoPago { get; set; } = string.Empty; // Transferencia, Efectivo, Simulado
    public string NumeroComprobante { get; set; } = string.Empty;
    public DateTime FechaPago { get; set; } = DateTime.UtcNow;
    public string Estado { get; set; } = "Confirmado"; // Confirmado, Anulado
}