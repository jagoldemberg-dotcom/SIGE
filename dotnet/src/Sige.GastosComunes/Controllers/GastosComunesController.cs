using Microsoft.AspNetCore.Mvc;
using Sige.GastosComunes.DTOs;
using Sige.GastosComunes.Services;

namespace Sige.GastosComunes.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GastosComunesController : ControllerBase
{
    private readonly IGastoComunService _service;

    public GastosComunesController(IGastoComunService service)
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

    [HttpGet("departamento/{departamentoId:int}/moroso")]
    public async Task<IActionResult> EsMoroso(int departamentoId)
    {
        var esMoroso = await _service.EsMorosoAsync(departamentoId);
        return Ok(new { departamentoId, esMoroso });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] GastoComunRequest request)
    {
        try
        {
            var created = await _service.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("prorrateo")]
    public async Task<IActionResult> GenerarProrrateo([FromBody] GenerarProrrateoRequest request)
    {
        try
        {
            var result = await _service.GenerarProrrateoAsync(request);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] GastoComunRequest request)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, request);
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