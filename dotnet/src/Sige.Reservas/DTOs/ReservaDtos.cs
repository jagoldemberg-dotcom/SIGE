namespace Sige.Reservas.DTOs;

public record ReservaRequest(
    int EspacioComunId,
    int DepartamentoId,
    DateTime FechaInicio,
    DateTime FechaFin, int Asistentes = 1
);

public record ActualizarEstadoReservaRequest(
    string Estado
);