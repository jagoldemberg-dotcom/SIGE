using Sige.Pagos.Models;

namespace Sige.Pagos.Repositories;

public interface IPagoRepository
{
    Task<IEnumerable<Pago>> GetAllAsync();
    Task<Pago?> GetByIdAsync(int id);
    Task<IEnumerable<Pago>> GetByDepartamentoAsync(int departamentoId);
    Task<Pago?> GetByComprobanteAsync(string numeroComprobante);
    Task<bool> ExistePagoConfirmadoPorGastoAsync(int gastoComunId);
    Task<Pago> CreateAsync(Pago entity);
    Task<bool> UpdateAsync(Pago entity);
    Task<bool> DeleteAsync(int id);
}