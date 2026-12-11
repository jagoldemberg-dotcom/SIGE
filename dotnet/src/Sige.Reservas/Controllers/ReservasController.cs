using Microsoft.AspNetCore.Mvc;
using Sige.Reservas.DTOs;
using Sige.Reservas.Services;

namespace Sige.Reservas.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservasController : ControllerBase
{
    private readonly IReservaService _service;

    public ReservasController(IReservaService service)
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

    [HttpGet("disponibilidad")]
    public async Task<IActionResult> Disponibilidad([FromQuery] int espacioComunId,[FromQuery] DateTime fechaInicio,[FromQuery] DateTime fechaFin,[FromQuery] int asistentes=1) {
        if(espacioComunId<=0 || asistentes<=0 || fechaInicio.ToUniversalTime()<=DateTime.UtcNow || fechaFin<=fechaInicio)return BadRequest(new {error="Rango inválido"});
        await using var db=await Db.Open();
        using(var cmd=Db.Cmd(db,"SELECT AFORO,ACTIVO,HORA_INICIO,HORA_FIN FROM ESPACIOS WHERE ID=:p0",espacioComunId))using(var rd=await cmd.ExecuteReaderAsync()){
          if(!await rd.ReadAsync())return NotFound();var tz=TimeZoneInfo.FindSystemTimeZoneById("America/Santiago");var ini=TimeZoneInfo.ConvertTimeFromUtc(fechaInicio.ToUniversalTime(),tz);var fin=TimeZoneInfo.ConvertTimeFromUtc(fechaFin.ToUniversalTime(),tz);
          if(rd.GetDecimal(1)!=1 || asistentes>rd.GetDecimal(0)||ini.Date!=fin.Date||ini.TimeOfDay<TimeSpan.FromHours((double)rd.GetDecimal(2))||fin.TimeOfDay>TimeSpan.FromHours((double)rd.GetDecimal(3)))return Ok(new {disponible=false});
        }
        var n=Convert.ToInt32(await Db.Scalar(db,"SELECT COUNT(*) FROM RESERVAS WHERE ESPACIO_ID=:p0 AND ESTADO='Confirmada' AND FECHA_INICIO<:p1 AND FECHA_FIN>:p2",espacioComunId,fechaFin.ToUniversalTime(),fechaInicio.ToUniversalTime()));return Ok(new {disponible=n==0});
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ReservaRequest request)
    {
        try
        {
            var created = await _service.CrearReservaAsync(request);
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
    public async Task<IActionResult> ActualizarEstado(int id, [FromBody] ActualizarEstadoReservaRequest request)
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