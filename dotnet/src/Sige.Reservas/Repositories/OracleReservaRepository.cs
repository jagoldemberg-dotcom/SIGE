using Sige.Reservas.Models;
using Oracle.ManagedDataAccess.Client;
namespace Sige.Reservas.Repositories;
public class OracleReservaRepository : IReservaRepository {
 private static async Task<List<Reserva>> Query(string where="",params object[] args){await using var c=await Db.Open();using var cmd=Db.Cmd(c,"SELECT ID,ESPACIO_ID,DEPARTAMENTO_ID,FECHA_INICIO,FECHA_FIN,ESTADO,ASISTENTES FROM RESERVAS "+where+" ORDER BY ID",args);using var rd=await cmd.ExecuteReaderAsync();var list=new List<Reserva>();while(await rd.ReadAsync())list.Add(new Reserva{Id=Convert.ToInt32(rd.GetDecimal(0)),EspacioComunId=Convert.ToInt32(rd.GetDecimal(1)),DepartamentoId=Convert.ToInt32(rd.GetDecimal(2)),FechaInicio=DateTime.SpecifyKind(rd.GetDateTime(3),DateTimeKind.Utc),FechaFin=DateTime.SpecifyKind(rd.GetDateTime(4),DateTimeKind.Utc),Estado=(rd.IsDBNull(5) ? "" : rd.GetString(5)),Asistentes=Convert.ToInt32(rd.GetDecimal(6))});return list;}
 public async Task<IEnumerable<Reserva>> GetAllAsync()=>await Query();
 public async Task<Reserva?> GetByIdAsync(int id)=>(await Query("WHERE ID=:p0",id)).FirstOrDefault();
 private static async Task<Reserva> Insert(OracleConnection c,Reserva e){e.Id=await Db.Insert(c,"INSERT INTO RESERVAS(ESPACIO_ID,DEPARTAMENTO_ID,FECHA_INICIO,FECHA_FIN,ESTADO,ASISTENTES) VALUES(:p0,:p1,:p2,:p3,:p4,:p5)",e.EspacioComunId,e.DepartamentoId,e.FechaInicio,e.FechaFin,e.Estado,e.Asistentes);return e;}
 public async Task<Reserva> CreateAsync(Reserva e){await using var c=await Db.Open();using var tx=c.BeginTransaction();await ValidateReservation(c,e);await Insert(c,e);tx.Commit();return e;}
 public async Task<bool> UpdateAsync(Reserva e){await using var c=await Db.Open();using var tx=c.BeginTransaction();var count=await Db.Exec(c,"UPDATE RESERVAS SET ESPACIO_ID=:p0,DEPARTAMENTO_ID=:p1,FECHA_INICIO=:p2,FECHA_FIN=:p3,ESTADO=:p4,ASISTENTES=:p5 WHERE ID=:p6",e.EspacioComunId,e.DepartamentoId,e.FechaInicio,e.FechaFin,e.Estado,e.Asistentes,e.Id);tx.Commit();return count>0;}
 public async Task<bool> DeleteAsync(int id){await using var c=await Db.Open();using var tx=c.BeginTransaction();var count=await Db.Exec(c,"DELETE FROM RESERVAS WHERE ID=:p0",id);tx.Commit();return count>0;}
 public async Task<IEnumerable<Reserva>> GetByDepartamentoAsync(int departamentoId)=>await Query("WHERE DEPARTAMENTO_ID=:p0",departamentoId);
 public async Task<bool> ExisteConflictoHorarioAsync(int espacioComunId,DateTime fechaInicio,DateTime fechaFin){await using var c=await Db.Open();return Convert.ToInt32(await Db.Scalar(c,"SELECT COUNT(*) FROM RESERVAS WHERE ESPACIO_ID=:p0 AND ESTADO='Confirmada' AND FECHA_INICIO<:p1 AND FECHA_FIN>:p2",espacioComunId,fechaFin,fechaInicio))>0;}
 private static async Task ValidateReservation(OracleConnection c,Reserva e){
  // Serializa solicitudes del mismo espacio incluso cuando llegan simultáneamente.
  using(var cmd=Db.Cmd(c,"SELECT AFORO,ACTIVO,HORA_INICIO,HORA_FIN FROM ESPACIOS WHERE ID=:p0 FOR UPDATE",e.EspacioComunId))using(var rd=await cmd.ExecuteReaderAsync()){
   if(!await rd.ReadAsync())throw new ArgumentException("Espacio inexistente");
   if(rd.GetDecimal(1)!=1 || e.Asistentes>rd.GetDecimal(0) || e.Asistentes<=0)throw new ArgumentException("Espacio inactivo o aforo excedido");
   var tz=TimeZoneInfo.FindSystemTimeZoneById("America/Santiago");var ini=TimeZoneInfo.ConvertTimeFromUtc(e.FechaInicio.ToUniversalTime(),tz);var fin=TimeZoneInfo.ConvertTimeFromUtc(e.FechaFin.ToUniversalTime(),tz);
   if(ini.Date!=fin.Date || ini.TimeOfDay<TimeSpan.FromHours((double)rd.GetDecimal(2)) || fin.TimeOfDay>TimeSpan.FromHours((double)rd.GetDecimal(3)))throw new ArgumentException("Fuera del horario habilitado");
  }
  if(await Db.Scalar(c,"SELECT ID FROM APARTMENTS WHERE ID=:p0 FOR UPDATE",e.DepartamentoId)==null)throw new ArgumentException("Departamento inexistente");
  if(Convert.ToInt32(await Db.Scalar(c,"SELECT COUNT(*) FROM GASTOS WHERE DEPARTAMENTO_ID=:p0 AND (ESTADO='Moroso' OR (ESTADO='Pendiente' AND VENCIMIENTO<SYS_EXTRACT_UTC(SYSTIMESTAMP)))",e.DepartamentoId))>0)throw new InvalidOperationException("Mantiene gastos comunes impagos");
  if(Convert.ToInt32(await Db.Scalar(c,"SELECT COUNT(*) FROM RESERVAS WHERE ESPACIO_ID=:p0 AND ESTADO='Confirmada' AND FECHA_INICIO<:p1 AND FECHA_FIN>:p2",e.EspacioComunId,e.FechaFin,e.FechaInicio))>0)throw new InvalidOperationException("Horario ocupado");
 }
}
