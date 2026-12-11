using Sige.Pagos.DTOs;
using Sige.Pagos.Models;
using Sige.Pagos.Repositories;

namespace Sige.Pagos.Services;

public class PagoService : IPagoService
{
    private static readonly string[] MetodosValidos = { "Transferencia", "Efectivo" };
    private static readonly string[] EstadosValidos = { "Confirmado", "Anulado" };

    private readonly IPagoRepository _repository;

    public PagoService(IPagoRepository repository)
    {
        _repository = repository;
    }

    public Task<IEnumerable<Pago>> GetAllAsync() => _repository.GetAllAsync();

    public Task<Pago?> GetByIdAsync(int id) => _repository.GetByIdAsync(id);

    public Task<IEnumerable<Pago>> GetByDepartamentoAsync(int departamentoId) =>
        _repository.GetByDepartamentoAsync(departamentoId);

    public async Task<Pago> RegistrarPagoAsync(PagoRequest request)
    {
        if (request.GastoComunId <= 0)
            throw new ArgumentException("El ID de gasto común es inválido.");
        if (request.DepartamentoId <= 0)
            throw new ArgumentException("El ID de departamento es inválido.");
        if (request.Monto <= 0)
            throw new ArgumentException("El monto del pago debe ser mayor a cero.");
        if (string.IsNullOrWhiteSpace(request.NumeroComprobante))
            throw new ArgumentException("El número de comprobante es obligatorio.");
        if (!MetodosValidos.Contains(request.MetodoPago, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("Método de pago no permitido. Use: Transferencia o Efectivo.");

        // Idempotencia: evitar comprobante duplicado
        var comprobanteExistente = await _repository.GetByComprobanteAsync(request.NumeroComprobante.Trim());
        if (comprobanteExistente is not null)
            throw new InvalidOperationException("Ya existe un pago registrado con ese número de comprobante.");

        // Evitar doble pago de un mismo gasto común
        if (await _repository.ExistePagoConfirmadoPorGastoAsync(request.GastoComunId))
            throw new InvalidOperationException("El gasto común indicado ya cuenta con un pago confirmado.");

        var pago = new Pago
        {
            GastoComunId = request.GastoComunId,
            DepartamentoId = request.DepartamentoId,
            Monto = request.Monto,
            MetodoPago = request.MetodoPago.Trim(),
            NumeroComprobante = request.NumeroComprobante.Trim(),
            FechaPago = DateTime.UtcNow,
            Estado = "Confirmado"
        };

        return await _repository.CreateAsync(pago);
    }

    public async Task<bool> ActualizarEstadoAsync(int id, string nuevoEstado)
    {
        if (!EstadosValidos.Contains(nuevoEstado, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("Estado inválido. Use: Confirmado o Anulado.");

        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return false;

        existing.Estado = nuevoEstado.Trim();
        return await _repository.UpdateAsync(existing);
    }

    public Task<bool> DeleteAsync(int id) => _repository.DeleteAsync(id);
}