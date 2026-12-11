using Moq;
using Sige.Pagos.DTOs;
using Sige.Pagos.Models;
using Sige.Pagos.Repositories;
using Sige.Pagos.Services;

namespace Sige.Pagos.Tests;

public class PagoServiceTests
{
    private readonly Mock<IPagoRepository> _repoMock;
    private readonly PagoService _service;

    public PagoServiceTests()
    {
        _repoMock = new Mock<IPagoRepository>();
        _service = new PagoService(_repoMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_RetornaListaDePagos()
    {
        _repoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Pago> { new() { Id = 1 } });

        var result = await _service.GetAllAsync();

        Assert.Single(result);
    }

    [Fact]
    public async Task GetByIdAsync_CuandoExiste_RetornaPago()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Pago { Id = 1, NumeroComprobante = "TRF-001" });

        var result = await _service.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal("TRF-001", result.NumeroComprobante);
    }

    [Fact]
    public async Task GetByDepartamentoAsync_RetornaPagosDelDepto()
    {
        _repoMock.Setup(r => r.GetByDepartamentoAsync(101))
                 .ReturnsAsync(new List<Pago> { new() { Id = 1, DepartamentoId = 101 } });

        var result = await _service.GetByDepartamentoAsync(101);

        Assert.Single(result);
    }

    [Fact]
    public async Task RegistrarPagoAsync_ConDatosValidos_CreaYConfirmaPago()
    {
        var req = new PagoRequest(2, 102, 85000m, "Transferencia", "TRF-999");
        _repoMock.Setup(r => r.GetByComprobanteAsync("TRF-999")).ReturnsAsync((Pago?)null);
        _repoMock.Setup(r => r.ExistePagoConfirmadoPorGastoAsync(2)).ReturnsAsync(false);
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Pago>()))
                 .ReturnsAsync((Pago p) => { p.Id = 10; return p; });

        var result = await _service.RegistrarPagoAsync(req);

        Assert.Equal(10, result.Id);
        Assert.Equal("Confirmado", result.Estado);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<Pago>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5000)]
    public async Task RegistrarPagoAsync_ConMontoInvalido_LanzaArgumentException(decimal monto)
    {
        var req = new PagoRequest(2, 102, monto, "Efectivo", "EFE-001");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.RegistrarPagoAsync(req));
    }

    [Fact]
    public async Task RegistrarPagoAsync_ConMetodoNoPermitido_LanzaArgumentException()
    {
        var req = new PagoRequest(2, 102, 50000m, "Cripto", "CRP-001");

        await Assert.ThrowsAsync<ArgumentException>(() => _service.RegistrarPagoAsync(req));
    }

    [Fact]
    public async Task RegistrarPagoAsync_ConComprobanteDuplicado_LanzaInvalidOperationException()
    {
        var req = new PagoRequest(2, 102, 50000m, "Transferencia", "TRF-DUP");
        _repoMock.Setup(r => r.GetByComprobanteAsync("TRF-DUP"))
                 .ReturnsAsync(new Pago { Id = 1, NumeroComprobante = "TRF-DUP" });

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.RegistrarPagoAsync(req));
    }

    [Fact]
    public async Task RegistrarPagoAsync_SiGastoYaTienePagoConfirmado_LanzaInvalidOperationException()
    {
        var req = new PagoRequest(1, 101, 100000m, "Transferencia", "SIM-002");
        _repoMock.Setup(r => r.GetByComprobanteAsync("SIM-002")).ReturnsAsync((Pago?)null);
        _repoMock.Setup(r => r.ExistePagoConfirmadoPorGastoAsync(1)).ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.RegistrarPagoAsync(req));
    }

    [Fact]
    public async Task ActualizarEstadoAsync_AAnulado_RetornaTrue()
    {
        var existente = new Pago { Id = 1, Estado = "Confirmado" };
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existente);
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Pago>())).ReturnsAsync(true);

        var ok = await _service.ActualizarEstadoAsync(1, "Anulado");

        Assert.True(ok);
        Assert.Equal("Anulado", existente.Estado);
    }

    [Fact]
    public async Task ActualizarEstadoAsync_ConEstadoInvalido_LanzaArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.ActualizarEstadoAsync(1, "Rechazado"));
    }

    [Fact]
    public async Task ActualizarEstadoAsync_CuandoNoExiste_RetornaFalse()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Pago?)null);

        var ok = await _service.ActualizarEstadoAsync(99, "Anulado");

        Assert.False(ok);
    }

    [Fact]
    public async Task DeleteAsync_CuandoExiste_RetornaTrue()
    {
        _repoMock.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        var ok = await _service.DeleteAsync(1);

        Assert.True(ok);
    }
}