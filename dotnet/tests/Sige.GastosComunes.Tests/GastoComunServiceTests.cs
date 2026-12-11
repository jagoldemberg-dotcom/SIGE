using Moq;
using Sige.GastosComunes.DTOs;
using Sige.GastosComunes.Models;
using Sige.GastosComunes.Repositories;
using Sige.GastosComunes.Services;

namespace Sige.GastosComunes.Tests;

public class GastoComunServiceTests
{
    private readonly Mock<IGastoComunRepository> _repoMock;
    private readonly GastoComunService _service;

    public GastoComunServiceTests()
    {
        _repoMock = new Mock<IGastoComunRepository>();
        _service = new GastoComunService(_repoMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_RetornaListaDeGastos()
    {
        _repoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<GastoComun> { new() { Id = 1 } });

        var result = await _service.GetAllAsync();

        Assert.Single(result);
    }

    [Fact]
    public async Task GetByIdAsync_CuandoExiste_RetornaGasto()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new GastoComun { Id = 1, Periodo = "2026-11" });

        var result = await _service.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal("2026-11", result.Periodo);
    }

    [Fact]
    public async Task EsMorosoAsync_CuandoTieneGastoMoroso_RetornaTrue()
    {
        _repoMock.Setup(r => r.GetByDepartamentoAsync(102))
                 .ReturnsAsync(new List<GastoComun> { new() { DepartamentoId = 102, Estado = "Moroso" } });

        var moroso = await _service.EsMorosoAsync(102);

        Assert.True(moroso);
    }

    [Fact]
    public async Task EsMorosoAsync_CuandoEstaAlDia_RetornaFalse()
    {
        _repoMock.Setup(r => r.GetByDepartamentoAsync(101))
                 .ReturnsAsync(new List<GastoComun> { new() { DepartamentoId = 101, Estado = "Pagado" } });

        var moroso = await _service.EsMorosoAsync(101);

        Assert.False(moroso);
    }

    [Fact]
    public async Task CreateAsync_ConDatosValidos_CreaGasto()
    {
        var req = new GastoComunRequest(101, "2026-12", 25m, 50000m, DateTime.Today.AddDays(10));
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<GastoComun>()))
                 .ReturnsAsync((GastoComun g) => { g.Id = 1; return g; });

        var result = await _service.CreateAsync(req);

        Assert.Equal(1, result.Id);
        Assert.Equal(50000m, result.MontoAsignado);
    }

    [Fact]
    public async Task CreateAsync_ConMontoNegativo_LanzaArgumentException()
    {
        var req = new GastoComunRequest(101, "2026-12", 25m, -500m, DateTime.Today);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(req));
    }

    [Fact]
    public async Task GenerarProrrateoAsync_CP03_CalculaMontosExactosSegunPorcentaje()
    {
        var req = new GenerarProrrateoRequest(
            "2026-12",
            1000000m,
            new DateTime(2026, 12, 10),
            new List<DepartamentoProrrateoDto>
            {
                new(101, 25m),
                new(102, 35m),
                new(103, 40m)
            }
        );

        int idSeq = 1;
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<GastoComun>()))
                 .ReturnsAsync((GastoComun g) => { g.Id = idSeq++; return g; });

        var result = (await _service.GenerarProrrateoAsync(req)).ToList();

        Assert.Equal(3, result.Count);
        Assert.Equal(250000m, result[0].MontoAsignado);
        Assert.Equal(350000m, result[1].MontoAsignado);
        Assert.Equal(400000m, result[2].MontoAsignado);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<GastoComun>()), Times.Exactly(3));
    }

    [Fact]
    public async Task GenerarProrrateoAsync_SiPorcentajesNoSuman100_LanzaArgumentException()
    {
        var req = new GenerarProrrateoRequest(
            "2026-12",
            1000000m,
            DateTime.Today,
            new List<DepartamentoProrrateoDto> { new(101, 50m), new(102, 30m) }
        );

        await Assert.ThrowsAsync<ArgumentException>(() => _service.GenerarProrrateoAsync(req));
    }

    [Fact]
    public async Task GenerarProrrateoAsync_ConMontoTotalCero_LanzaArgumentException()
    {
        var req = new GenerarProrrateoRequest(
            "2026-12",
            0m,
            DateTime.Today,
            new List<DepartamentoProrrateoDto> { new(101, 100m) }
        );

        await Assert.ThrowsAsync<ArgumentException>(() => _service.GenerarProrrateoAsync(req));
    }

    [Fact]
    public async Task GenerarProrrateoAsync_SinDepartamentos_LanzaArgumentException()
    {
        var req = new GenerarProrrateoRequest("2026-12", 500000m, DateTime.Today, new());

        await Assert.ThrowsAsync<ArgumentException>(() => _service.GenerarProrrateoAsync(req));
    }

    [Fact]
    public async Task UpdateAsync_CuandoNoExiste_RetornaFalse()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((GastoComun?)null);

        var ok = await _service.UpdateAsync(99, new GastoComunRequest(101, "2026-12", 10m, 10000m, DateTime.Today));

        Assert.False(ok);
    }

    [Fact]
    public async Task DeleteAsync_CuandoExiste_RetornaTrue()
    {
        _repoMock.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        var ok = await _service.DeleteAsync(1);

        Assert.True(ok);
    }
    [Fact]
    public async Task Prorrateo_ConservaPesosEnteros()
    {
        _repoMock.Setup(r=>r.CreateAsync(It.IsAny<GastoComun>())).ReturnsAsync((GastoComun g)=>g);
        var result=await _service.GenerarProrrateoAsync(new GenerarProrrateoRequest("2031-01",101m,DateTime.UtcNow.AddDays(30),new(){new(1,50m),new(2,50m)}));
        Assert.Equal(101m,result.Sum(x=>x.MontoAsignado));
    }
    [Theory]
    [InlineData("BAD")]
    [InlineData("2026-13")]
    [InlineData("2026-00")]
    public async Task PeriodoInvalido(string periodo)
    {
        await Assert.ThrowsAsync<ArgumentException>(()=>_service.CreateAsync(new GastoComunRequest(1,periodo,100m,1000m,DateTime.UtcNow.AddDays(5))));
    }
}