using Sige.GastosComunes.Models;
using Oracle.ManagedDataAccess.Client;
namespace Sige.GastosComunes.Repositories;
public class OracleGastoComunRepository : IGastoComunRepository {
 private static async Task<List<GastoComun>> Query(string where="",params object[] args){await using var c=await Db.Open();using var cmd=Db.Cmd(c,"SELECT ID,DEPARTAMENTO_ID,PERIODO,PORCENTAJE,MONTO,ESTADO,VENCIMIENTO FROM GASTOS "+where+" ORDER BY ID",args);using var rd=await cmd.ExecuteReaderAsync();var list=new List<GastoComun>();while(await rd.ReadAsync())list.Add(new GastoComun{Id=Convert.ToInt32(rd.GetDecimal(0)),DepartamentoId=Convert.ToInt32(rd.GetDecimal(1)),Periodo=(rd.IsDBNull(2) ? "" : rd.GetString(2)),PorcentajeProrrateo=rd.GetDecimal(3),MontoAsignado=rd.GetDecimal(4),Estado=(rd.IsDBNull(5) ? "" : rd.GetString(5)),FechaVencimiento=DateTime.SpecifyKind(rd.GetDateTime(6),DateTimeKind.Utc)});return list;}
 public async Task<IEnumerable<GastoComun>> GetAllAsync()=>await Query();
 public async Task<GastoComun?> GetByIdAsync(int id)=>(await Query("WHERE ID=:p0",id)).FirstOrDefault();
 private static async Task<GastoComun> Insert(OracleConnection c,GastoComun e){e.Id=await Db.Insert(c,"INSERT INTO GASTOS(DEPARTAMENTO_ID,PERIODO,PORCENTAJE,MONTO,ESTADO,VENCIMIENTO) VALUES(:p0,:p1,:p2,:p3,:p4,:p5)",e.DepartamentoId,e.Periodo,e.PorcentajeProrrateo,e.MontoAsignado,e.Estado,e.FechaVencimiento);return e;}
 public async Task<GastoComun> CreateAsync(GastoComun e){await using var c=await Db.Open();using var tx=c.BeginTransaction();await Insert(c,e);tx.Commit();return e;}
 public async Task<bool> UpdateAsync(GastoComun e){await using var c=await Db.Open();using var tx=c.BeginTransaction();var count=await Db.Exec(c,"UPDATE GASTOS SET DEPARTAMENTO_ID=:p0,PERIODO=:p1,PORCENTAJE=:p2,MONTO=:p3,ESTADO=:p4,VENCIMIENTO=:p5 WHERE ID=:p6 AND ESTADO<>'Pagado' AND NOT EXISTS (SELECT 1 FROM WEBPAY_TX WHERE GASTO_ID=GASTOS.ID)",e.DepartamentoId,e.Periodo,e.PorcentajeProrrateo,e.MontoAsignado,e.Estado,e.FechaVencimiento,e.Id);tx.Commit();return count>0;}
 public async Task<bool> DeleteAsync(int id){await using var c=await Db.Open();using var tx=c.BeginTransaction();var count=await Db.Exec(c,"DELETE FROM GASTOS WHERE ID=:p0 AND ESTADO<>'Pagado'",id);tx.Commit();return count>0;}
 public async Task<IEnumerable<GastoComun>> GetByDepartamentoAsync(int departamentoId)=>await Query("WHERE DEPARTAMENTO_ID=:p0",departamentoId);
 public async Task<IEnumerable<GastoComun>> CreateBatchAsync(IEnumerable<GastoComun> items){await using var c=await Db.Open();using var tx=c.BeginTransaction();var list=new List<GastoComun>();foreach(var e in items)list.Add(await Insert(c,e));tx.Commit();return list;}
}
