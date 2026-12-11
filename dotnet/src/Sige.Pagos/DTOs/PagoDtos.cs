namespace Sige.Pagos.DTOs;

public record PagoRequest(
    int GastoComunId,
    int DepartamentoId,
    decimal Monto,
    string MetodoPago,
    string NumeroComprobante
);

public record ActualizarEstadoPagoRequest(
    string Estado
);