using Moq;
using Sige.Reservas.DTOs;
using Sige.Reservas.Models;
using Sige.Reservas.Repositories;
using Sige.Reservas.Services;

namespace Sige.Reservas.Tests;

public class ReservaServiceTests
{
    private readonly Mock<IReservaRepository> _repoMock;
    private readonly Mock<IMorosidadService> _morosidadMock;
    private readonly ReservaService _service;

    public ReservaServiceTests()
    {
        _repoMock = new Mock<IReservaRepository>();
        _morosidadMock = new Mock<IMorosidadService>();
        _service = new ReservaService(_repoMock.Object, _morosidadMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_RetornaListaDeReservas()
    {
        _repoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Reserva> { new() { Id = 1 } });

        var result = await _service.GetAllAsync();

        Assert.Single(result);
    }

    [Fact]
    public async Task GetByIdAsync_CuandoExiste_RetornaReserva()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Reserva { Id = 1, EspacioComunId = 1 });

        var result = await _service.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
    }

    [Fact]
    public async Task GetByIdAsync_CuandoNoExiste_RetornaNull()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Reserva?)null);

        var result = await _service.GetByIdAsync(99);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByDepartamentoAsync_RetornaReservasDelDepto()
    {
        _repoMock.Setup(r => r.GetByDepartamentoAsync(101))
                 .ReturnsAsync(new List<Reserva> { new() { Id = 1, DepartamentoId = 101 } });

        var result = await _service.GetByDepartamentoAsync(101);

        Assert.Single(result);
    }

    [Fact]
    public async Task CrearReservaAsync_CuandoEstaAlDiaYDisponible_CreaConfirmada()
    {
        var inicio = DateTime.UtcNow.Date.AddDays(7).AddHours(18);
        var fin = inicio.AddHours(2);
        var req = new ReservaRequest(1, 101, inicio, fin);

        _morosidadMock.Setup(m => m.EsMorosoAsync(101)).ReturnsAsync(false);
        _repoMock.Setup(r => r.ExisteConflictoHorarioAsync(1, inicio, fin)).ReturnsAsync(false);
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Reserva>()))
                 .ReturnsAsync((Reserva r) => { r.Id = 5; return r; });

        var result = await _service.CrearReservaAsync(req);

        Assert.Equal(5, result.Id);
        Assert.Equal("Confirmada", result.Estado);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<Reserva>()), Times.Once);
    }

    [Fact]
    public async Task CrearReservaAsync_CP01_CuandoDepartamentoEsMoroso_BloqueaReserva()
    {
        var inicio = DateTime.UtcNow.Date.AddDays(7).AddHours(18);
        var req = new ReservaRequest(1, 102, inicio, inicio.AddHours(2));

        _morosidadMock.Setup(m => m.EsMorosoAsync(102)).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CrearReservaAsync(req));
        Assert.Contains("impagos", ex.Message);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<Reserva>()), Times.Never);
    }

    [Fact]
    public async Task CrearReservaAsync_CP02_CuandoHorarioEstaOcupado_BloqueaReservaDuplicada()
    {
        var inicio = DateTime.UtcNow.Date.AddDays(7).AddHours(20);
        var fin = inicio.AddHours(3);
        var req = new ReservaRequest(1, 101, inicio, fin);

        _morosidadMock.Setup(m => m.EsMorosoAsync(101)).ReturnsAsync(false);
        _repoMock.Setup(r => r.ExisteConflictoHorarioAsync(1, inicio, fin)).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CrearReservaAsync(req));
        Assert.Contains("reservado", ex.Message);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<Reserva>()), Times.Never);
    }

    [Fact]
    public async Task CrearReservaAsync_ConFechaFinAnteriorAInicio_LanzaArgumentException()
    {
        var inicio = DateTime.UtcNow.Date.AddDays(7).AddHours(20);
        var req = new ReservaRequest(1, 101, inicio, inicio.AddHours(-1));

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CrearReservaAsync(req));
    }

    [Theory]
    [InlineData(0, 101)]
    [InlineData(1, 0)]
    public async Task CrearReservaAsync_ConIdsInvalidos_LanzaArgumentException(int espacioId, int deptoId)
    {
        var inicio = DateTime.UtcNow.Date.AddDays(7).AddHours(18);
        var req = new ReservaRequest(espacioId, deptoId, inicio, inicio.AddHours(1));

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CrearReservaAsync(req));
    }

    [Fact]
    public async Task ActualizarEstadoAsync_ACancelada_RetornaTrue()
    {
        var existente = new Reserva { Id = 1, Estado = "Confirmada" };
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existente);
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Reserva>())).ReturnsAsync(true);

        var ok = await _service.ActualizarEstadoAsync(1, "Cancelada");

        Assert.True(ok);
        Assert.Equal("Cancelada", existente.Estado);
    }

    [Fact]
    public async Task ActualizarEstadoAsync_ConEstadoInvalido_LanzaArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.ActualizarEstadoAsync(1, "Pendiente"));
    }

    [Fact]
    public async Task ActualizarEstadoAsync_CuandoNoExiste_RetornaFalse()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Reserva?)null);

        var ok = await _service.ActualizarEstadoAsync(99, "Cancelada");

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