using Sige.Reservas.DTOs;
using Sige.Reservas.Models;

namespace Sige.Reservas.Services;

public interface IReservaService
{
    Task<IEnumerable<Reserva>> GetAllAsync();
    Task<Reserva?> GetByIdAsync(int id);
    Task<IEnumerable<Reserva>> GetByDepartamentoAsync(int departamentoId);
    Task<Reserva> CrearReservaAsync(ReservaRequest request);
    Task<bool> ActualizarEstadoAsync(int id, string nuevoEstado);
    Task<bool> DeleteAsync(int id);
}