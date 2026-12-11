using Sige.Pagos.DTOs;
using Sige.Pagos.Models;

namespace Sige.Pagos.Services;

public interface IPagoService
{
    Task<IEnumerable<Pago>> GetAllAsync();
    Task<Pago?> GetByIdAsync(int id);
    Task<IEnumerable<Pago>> GetByDepartamentoAsync(int departamentoId);
    Task<Pago> RegistrarPagoAsync(PagoRequest request);
    Task<bool> ActualizarEstadoAsync(int id, string nuevoEstado);
    Task<bool> DeleteAsync(int id);
}