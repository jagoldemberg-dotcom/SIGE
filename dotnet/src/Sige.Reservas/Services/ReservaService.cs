using Sige.Reservas.DTOs;
using Sige.Reservas.Models;
using Sige.Reservas.Repositories;

namespace Sige.Reservas.Services;

public class ReservaService : IReservaService
{
    private static readonly string[] EstadosValidos = { "Confirmada", "Cancelada" };

    private readonly IReservaRepository _repository;
    private readonly IMorosidadService _morosidadService;

    public ReservaService(IReservaRepository repository, IMorosidadService morosidadService)
    {
        _repository = repository;
        _morosidadService = morosidadService;
    }

    public Task<IEnumerable<Reserva>> GetAllAsync() => _repository.GetAllAsync();

    public Task<Reserva?> GetByIdAsync(int id) => _repository.GetByIdAsync(id);

    public Task<IEnumerable<Reserva>> GetByDepartamentoAsync(int departamentoId) =>
        _repository.GetByDepartamentoAsync(departamentoId);

    public async Task<Reserva> CrearReservaAsync(ReservaRequest request)
    {
        if (request.EspacioComunId <= 0)
            throw new ArgumentException("El ID del espacio común es inválido.");
        if (request.DepartamentoId <= 0)
            throw new ArgumentException("El ID del departamento es inválido.");
        if (request.Asistentes <= 0 || request.FechaInicio.ToUniversalTime() <= DateTime.UtcNow) throw new ArgumentException("Asistentes o fecha inválidos");
        if (request.FechaFin <= request.FechaInicio)
            throw new ArgumentException("La fecha de término debe ser posterior a la fecha de inicio.");

        // CP01: Bloqueo por morosidad
        if (await _morosidadService.EsMorosoAsync(request.DepartamentoId))
            throw new InvalidOperationException("Mantiene gastos comunes impagos.");

        // CP02: Prevención de reservas duplicadas o solapadas
        if (await _repository.ExisteConflictoHorarioAsync(request.EspacioComunId, request.FechaInicio.ToUniversalTime(), request.FechaFin.ToUniversalTime()))
            throw new InvalidOperationException("El espacio común ya se encuentra reservado en ese horario.");

        var reserva = new Reserva
        {
            EspacioComunId = request.EspacioComunId,
            DepartamentoId = request.DepartamentoId,
            FechaInicio = request.FechaInicio.ToUniversalTime(),
            FechaFin = request.FechaFin.ToUniversalTime(), Asistentes=request.Asistentes,
            Estado = "Confirmada"
        };

        return await _repository.CreateAsync(reserva);
    }

    public async Task<bool> ActualizarEstadoAsync(int id, string nuevoEstado)
    {
        if (!EstadosValidos.Contains(nuevoEstado, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("Estado inválido. Use: Confirmada o Cancelada.");

        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return false;

        if (!nuevoEstado.Equals("Cancelada",StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Solo se permite cancelar; cree una nueva reserva para confirmar");
        existing.Estado = "Cancelada";
        return await _repository.UpdateAsync(existing);
    }

    public Task<bool> DeleteAsync(int id) => _repository.DeleteAsync(id);
}