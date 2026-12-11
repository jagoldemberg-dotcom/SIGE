using Sige.GastosComunes.Models;

namespace Sige.GastosComunes.Repositories;

public interface IGastoComunRepository
{
    Task<IEnumerable<GastoComun>> GetAllAsync();
    Task<GastoComun?> GetByIdAsync(int id);
    Task<IEnumerable<GastoComun>> GetByDepartamentoAsync(int departamentoId);
    Task<GastoComun> CreateAsync(GastoComun entity);
    Task<bool> UpdateAsync(GastoComun entity);
    Task<bool> DeleteAsync(int id);
}