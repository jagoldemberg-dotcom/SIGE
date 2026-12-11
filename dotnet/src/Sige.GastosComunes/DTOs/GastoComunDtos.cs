namespace Sige.GastosComunes.DTOs;

public record GastoComunRequest(
    int DepartamentoId,
    string Periodo,
    decimal PorcentajeProrrateo,
    decimal MontoAsignado,
    DateTime FechaVencimiento,
    string Estado = "Pendiente"
);

public record DepartamentoProrrateoDto(
    int DepartamentoId,
    decimal PorcentajeProrrateo
);

public record GenerarProrrateoRequest(
    string Periodo,
    decimal MontoTotalEdificio,
    DateTime FechaVencimiento,
    List<DepartamentoProrrateoDto> Departamentos
);