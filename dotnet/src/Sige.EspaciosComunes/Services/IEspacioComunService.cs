using Sige.EspaciosComunes.DTOs;
using Sige.EspaciosComunes.Models;

namespace Sige.EspaciosComunes.Services;

public interface IEspacioComunService
{
    Task<IEnumerable<EspacioComun>> GetAllAsync();
    Task<EspacioComun?> GetByIdAsync(int id);
    Task<EspacioComun> CreateAsync(EspacioComunRequest request);
    Task<bool> UpdateAsync(int id, EspacioComunRequest request);
    Task<bool> DeleteAsync(int id);
}