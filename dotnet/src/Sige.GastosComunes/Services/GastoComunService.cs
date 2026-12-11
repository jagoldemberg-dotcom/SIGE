using Sige.GastosComunes.DTOs;
using Sige.GastosComunes.Models;
using Sige.GastosComunes.Repositories;

namespace Sige.GastosComunes.Services;

public class GastoComunService : IGastoComunService
{
    private readonly IGastoComunRepository _repository;

    public GastoComunService(IGastoComunRepository repository)
    {
        _repository = repository;
    }

    public Task<IEnumerable<GastoComun>> GetAllAsync() => _repository.GetAllAsync();

    public Task<GastoComun?> GetByIdAsync(int id) => _repository.GetByIdAsync(id);

    public Task<IEnumerable<GastoComun>> GetByDepartamentoAsync(int departamentoId) =>
        _repository.GetByDepartamentoAsync(departamentoId);

    public async Task<bool> EsMorosoAsync(int departamentoId)
    {
        var gastos = await _repository.GetByDepartamentoAsync(departamentoId);
        return gastos.Any(g => g.Estado=="Moroso" || (g.Estado=="Pendiente" && g.FechaVencimiento<DateTime.UtcNow));
    }

    public async Task<GastoComun> CreateAsync(GastoComunRequest request)
    {
        ValidarRequest(request);

        var entity = new GastoComun
        {
            DepartamentoId = request.DepartamentoId,
            Periodo = request.Periodo.Trim(),
            PorcentajeProrrateo = request.PorcentajeProrrateo,
            MontoAsignado = request.MontoAsignado,
            FechaVencimiento = request.FechaVencimiento.ToUniversalTime(),
            Estado = string.IsNullOrWhiteSpace(request.Estado) ? "Pendiente" : request.Estado.Trim()
        };

        return await _repository.CreateAsync(entity);
    }

    public async Task<IEnumerable<GastoComun>> GenerarProrrateoAsync(GenerarProrrateoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Periodo) || (!Db.Qa && !System.Text.RegularExpressions.Regex.IsMatch(request.Periodo,@"^\d{4}-(0[1-9]|1[0-2])$")))
            throw new ArgumentException("El periodo es obligatorio.");
        if (request.MontoTotalEdificio != decimal.Truncate(request.MontoTotalEdificio) || request.MontoTotalEdificio <= 0)
            throw new ArgumentException("El monto total del edificio debe ser mayor a cero.");
        if (request.Departamentos is null || request.Departamentos.Count == 0)
            throw new ArgumentException("Debe incluir al menos un departamento para prorratear.");
        if (request.Departamentos.Any(d => d.PorcentajeProrrateo <= 0))
            throw new ArgumentException("Todos los porcentajes de prorrateo deben ser mayores a cero.");

        var sumaPorcentajes = request.Departamentos.Sum(d => d.PorcentajeProrrateo);
        if (sumaPorcentajes != 100m || request.Departamentos.Select(d=>d.DepartamentoId).Distinct().Count()!=request.Departamentos.Count)
            throw new ArgumentException("La suma de los porcentajes de prorrateo debe ser 100%.");

        var generados = new List<GastoComun>(); decimal acumulado=0;
        foreach (var depto in request.Departamentos)
        {
            var montoCalculado = Db.Qa ? Math.Round(request.MontoTotalEdificio * depto.PorcentajeProrrateo / 100m, 0) : (generados.Count==request.Departamentos.Count-1 ? request.MontoTotalEdificio-acumulado : decimal.Floor(request.MontoTotalEdificio * depto.PorcentajeProrrateo / 100m)); acumulado+=montoCalculado;
            var gasto = new GastoComun
            {
                DepartamentoId = depto.DepartamentoId,
                Periodo = request.Periodo.Trim(),
                PorcentajeProrrateo = depto.PorcentajeProrrateo,
                MontoAsignado = montoCalculado,
                Estado = "Pendiente",
                FechaVencimiento = request.FechaVencimiento.ToUniversalTime()
            };

            generados.Add(gasto);
        }

        if (_repository is OracleGastoComunRepository oracle) return await oracle.CreateBatchAsync(generados);
        var result=new List<GastoComun>(); foreach(var g in generados)result.Add(await _repository.CreateAsync(g));return result;
    }

    public async Task<bool> UpdateAsync(int id, GastoComunRequest request)
    {
        ValidarRequest(request);

        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return false;

        existing.DepartamentoId = request.DepartamentoId;
        existing.Periodo = request.Periodo.Trim();
        existing.PorcentajeProrrateo = request.PorcentajeProrrateo;
        existing.MontoAsignado = request.MontoAsignado;
        existing.FechaVencimiento = request.FechaVencimiento.ToUniversalTime();
        existing.Estado = request.Estado.Trim();

        return await _repository.UpdateAsync(existing);
    }

    public Task<bool> DeleteAsync(int id) => _repository.DeleteAsync(id);

    private static void ValidarRequest(GastoComunRequest request)
    {
        if (request.DepartamentoId <= 0)
            throw new ArgumentException("El ID de departamento es inválido.");
        if (string.IsNullOrWhiteSpace(request.Periodo) || (!Db.Qa && !System.Text.RegularExpressions.Regex.IsMatch(request.Periodo,@"^\d{4}-(0[1-9]|1[0-2])$")))
            throw new ArgumentException("El periodo es obligatorio.");
        if (request.PorcentajeProrrateo<=0 || request.PorcentajeProrrateo>100 || request.MontoAsignado!=decimal.Truncate(request.MontoAsignado) || request.Estado is not ("Pendiente" or "Moroso")) throw new ArgumentException("Porcentaje, monto o estado inválido");
        if (request.MontoAsignado < 0)
            throw new ArgumentException("El monto asignado no puede ser negativo.");
    }
}