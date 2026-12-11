using Sige.EspaciosComunes.Models;

namespace Sige.EspaciosComunes.Repositories;

public interface IEspacioComunRepository
{
    Task<IEnumerable<EspacioComun>> GetAllAsync();
    Task<EspacioComun?> GetByIdAsync(int id);
    Task<EspacioComun> CreateAsync(EspacioComun entity);
    Task<bool> UpdateAsync(EspacioComun entity);
    Task<bool> DeleteAsync(int id);
}