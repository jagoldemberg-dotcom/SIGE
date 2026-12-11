using Microsoft.AspNetCore.Mvc;
using Sige.Pagos.DTOs;
using Sige.Pagos.Services;

namespace Sige.Pagos.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PagosController : ControllerBase
{
    private readonly IPagoService _service;

    public PagosController(IPagoService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _service.GetByIdAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpGet("departamento/{departamentoId:int}")]
    public async Task<IActionResult> GetByDepartamento(int departamentoId) =>
        Ok(await _service.GetByDepartamentoAsync(departamentoId));

    [HttpPost]
    public async Task<IActionResult> Registrar([FromBody] PagoRequest request)
    {
        try
        {
            var created = await _service.RegistrarPagoAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [HttpPatch("{id:int}/estado")]
    public async Task<IActionResult> ActualizarEstado(int id, [FromBody] ActualizarEstadoPagoRequest request)
    {
        try
        {
            var updated = await _service.ActualizarEstadoAsync(id, request.Estado);
            return updated ? NoContent() : NotFound();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _service.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}