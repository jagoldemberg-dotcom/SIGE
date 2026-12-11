using Sige.EspaciosComunes.DTOs;
using Sige.EspaciosComunes.Models;
using Sige.EspaciosComunes.Repositories;

namespace Sige.EspaciosComunes.Services;

public class EspacioComunService : IEspacioComunService
{
    private readonly IEspacioComunRepository _repository;

    public EspacioComunService(IEspacioComunRepository repository)
    {
        _repository = repository;
    }

    public Task<IEnumerable<EspacioComun>> GetAllAsync() => _repository.GetAllAsync();

    public Task<EspacioComun?> GetByIdAsync(int id) => _repository.GetByIdAsync(id);

    public async Task<EspacioComun> CreateAsync(EspacioComunRequest request)
    {
        ValidarRequest(request);

        var entity = new EspacioComun
        {
            Nombre = request.Nombre.Trim(),
            Descripcion = request.Descripcion?.Trim() ?? string.Empty,
            AforoMaximo = request.AforoMaximo,
            CostoReserva = request.CostoReserva,
            Activo = request.Activo, HoraInicio = request.HoraInicio, HoraFin = request.HoraFin
        };

        return await _repository.CreateAsync(entity);
    }

    public async Task<bool> UpdateAsync(int id, EspacioComunRequest request)
    {
        ValidarRequest(request);

        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return false;

        existing.Nombre = request.Nombre.Trim();
        existing.Descripcion = request.Descripcion?.Trim() ?? string.Empty;
        existing.AforoMaximo = request.AforoMaximo;
        existing.CostoReserva = request.CostoReserva;
        existing.Activo = request.Activo; existing.HoraInicio=request.HoraInicio; existing.HoraFin=request.HoraFin;

        return await _repository.UpdateAsync(existing);
    }

    public Task<bool> DeleteAsync(int id) => _repository.DeleteAsync(id);

    private static void ValidarRequest(EspacioComunRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Nombre))
            throw new ArgumentException("El nombre del espacio común es obligatorio.");
        if (request.HoraInicio<0 || request.HoraFin>24 || request.HoraFin<=request.HoraInicio) throw new ArgumentException("Horario inválido");
        if (!Db.Qa && request.AforoMaximo <= 0)
            throw new ArgumentException("El aforo máximo debe ser mayor a cero.");
        if (request.CostoReserva < 0)
            throw new ArgumentException("El costo de reserva no puede ser negativo.");
    }
}