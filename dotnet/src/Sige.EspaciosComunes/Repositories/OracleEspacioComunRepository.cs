using Sige.EspaciosComunes.Models;
using Oracle.ManagedDataAccess.Client;
namespace Sige.EspaciosComunes.Repositories;
public class OracleEspacioComunRepository : IEspacioComunRepository {
 private static async Task<List<EspacioComun>> Query(string where="",params object[] args){await using var c=await Db.Open();using var cmd=Db.Cmd(c,"SELECT ID,NOMBRE,DESCRIPCION,AFORO,COSTO,ACTIVO,HORA_INICIO,HORA_FIN FROM ESPACIOS "+where+" ORDER BY ID",args);using var rd=await cmd.ExecuteReaderAsync();var list=new List<EspacioComun>();while(await rd.ReadAsync())list.Add(new EspacioComun{Id=Convert.ToInt32(rd.GetDecimal(0)),Nombre=(rd.IsDBNull(1) ? "" : rd.GetString(1)),Descripcion=(rd.IsDBNull(2) ? "" : rd.GetString(2)),AforoMaximo=Convert.ToInt32(rd.GetDecimal(3)),CostoReserva=rd.GetDecimal(4),Activo=rd.GetDecimal(5)==1,HoraInicio=Convert.ToInt32(rd.GetDecimal(6)),HoraFin=Convert.ToInt32(rd.GetDecimal(7))});return list;}
 public async Task<IEnumerable<EspacioComun>> GetAllAsync()=>await Query();
 public async Task<EspacioComun?> GetByIdAsync(int id)=>(await Query("WHERE ID=:p0",id)).FirstOrDefault();
 private static async Task<EspacioComun> Insert(OracleConnection c,EspacioComun e){e.Id=await Db.Insert(c,"INSERT INTO ESPACIOS(NOMBRE,DESCRIPCION,AFORO,COSTO,ACTIVO,HORA_INICIO,HORA_FIN) VALUES(:p0,:p1,:p2,:p3,:p4,:p5,:p6)",e.Nombre,e.Descripcion,e.AforoMaximo,e.CostoReserva,e.Activo ? 1 : 0,e.HoraInicio,e.HoraFin);return e;}
 public async Task<EspacioComun> CreateAsync(EspacioComun e){await using var c=await Db.Open();using var tx=c.BeginTransaction();await Insert(c,e);tx.Commit();return e;}
 public async Task<bool> UpdateAsync(EspacioComun e){await using var c=await Db.Open();using var tx=c.BeginTransaction();var count=await Db.Exec(c,"UPDATE ESPACIOS SET NOMBRE=:p0,DESCRIPCION=:p1,AFORO=:p2,COSTO=:p3,ACTIVO=:p4,HORA_INICIO=:p5,HORA_FIN=:p6 WHERE ID=:p7",e.Nombre,e.Descripcion,e.AforoMaximo,e.CostoReserva,e.Activo ? 1 : 0,e.HoraInicio,e.HoraFin,e.Id);tx.Commit();return count>0;}
 public async Task<bool> DeleteAsync(int id){await using var c=await Db.Open();using var tx=c.BeginTransaction();var count=await Db.Exec(c,"DELETE FROM ESPACIOS WHERE ID=:p0",id);tx.Commit();return count>0;}
}
