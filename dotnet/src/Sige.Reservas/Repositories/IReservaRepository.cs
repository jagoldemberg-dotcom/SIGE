using Sige.Reservas.Models;

namespace Sige.Reservas.Repositories;

public interface IReservaRepository
{
    Task<IEnumerable<Reserva>> GetAllAsync();
    Task<Reserva?> GetByIdAsync(int id);
    Task<IEnumerable<Reserva>> GetByDepartamentoAsync(int departamentoId);
    Task<bool> ExisteConflictoHorarioAsync(int espacioComunId, DateTime fechaInicio, DateTime fechaFin);
    Task<Reserva> CreateAsync(Reserva entity);
    Task<bool> UpdateAsync(Reserva entity);
    Task<bool> DeleteAsync(int id);
}