using Moq;
using Sige.EspaciosComunes.DTOs;
using Sige.EspaciosComunes.Models;
using Sige.EspaciosComunes.Repositories;
using Sige.EspaciosComunes.Services;

namespace Sige.EspaciosComunes.Tests;

public class EspacioComunServiceTests
{
    private readonly Mock<IEspacioComunRepository> _repoMock;
    private readonly EspacioComunService _service;

    public EspacioComunServiceTests()
    {
        _repoMock = new Mock<IEspacioComunRepository>();
        _service = new EspacioComunService(_repoMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_RetornaListaDeEspacios()
    {
        var lista = new List<EspacioComun> { new() { Id = 1, Nombre = "Quincho" } };
        _repoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(lista);

        var result = await _service.GetAllAsync();

        Assert.Single(result);
    }

    [Fact]
    public async Task GetByIdAsync_CuandoExiste_RetornaEspacio()
    {
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new EspacioComun { Id = 1, Nombre = "Quincho" });

        var result = await _service.GetByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal("Quincho", result.Nombre);
    }

    [Fact]
    public async Task GetByIdAsync_CuandoNoExiste_RetornaNull()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((EspacioComun?)null);

        var result = await _service.GetByIdAsync(99);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_ConDatosValidos_CreaYRetornaEspacio()
    {
        var request = new EspacioComunRequest("Piscina", "Área exterior", 30, 5000);
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<EspacioComun>()))
                 .ReturnsAsync((EspacioComun e) => { e.Id = 1; return e; });

        var result = await _service.CreateAsync(request);

        Assert.Equal(1, result.Id);
        Assert.Equal("Piscina", result.Nombre);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<EspacioComun>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ConNombreVacio_LanzaArgumentException()
    {
        var request = new EspacioComunRequest("   ", "Desc", 10, 0);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task CreateAsync_ConAforoInvalido_LanzaArgumentException(int aforo)
    {
        var request = new EspacioComunRequest("Gimnasio", "Desc", aforo, 0);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_ConCostoNegativo_LanzaArgumentException()
    {
        var request = new EspacioComunRequest("Quincho", "Desc", 10, -1000);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(request));
    }

    [Fact]
    public async Task UpdateAsync_CuandoExisteYDatosValidos_RetornaTrue()
    {
        var existente = new EspacioComun { Id = 1, Nombre = "Viejo", AforoMaximo = 10 };
        _repoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existente);
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<EspacioComun>())).ReturnsAsync(true);

        var ok = await _service.UpdateAsync(1, new EspacioComunRequest("Nuevo", "Desc", 25, 10000));

        Assert.True(ok);
        Assert.Equal("Nuevo", existente.Nombre);
    }

    [Fact]
    public async Task UpdateAsync_CuandoNoExiste_RetornaFalse()
    {
        _repoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((EspacioComun?)null);

        var ok = await _service.UpdateAsync(99, new EspacioComunRequest("Nuevo", "Desc", 10, 0));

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