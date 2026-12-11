using Sige.GastosComunes.DTOs;
using Sige.GastosComunes.Models;

namespace Sige.GastosComunes.Services;

public interface IGastoComunService
{
    Task<IEnumerable<GastoComun>> GetAllAsync();
    Task<GastoComun?> GetByIdAsync(int id);
    Task<IEnumerable<GastoComun>> GetByDepartamentoAsync(int departamentoId);
    Task<bool> EsMorosoAsync(int departamentoId);
    Task<GastoComun> CreateAsync(GastoComunRequest request);
    Task<IEnumerable<GastoComun>> GenerarProrrateoAsync(GenerarProrrateoRequest request);
    Task<bool> UpdateAsync(int id, GastoComunRequest request);
    Task<bool> DeleteAsync(int id);
}