using Sige.Pagos.Models;
using Oracle.ManagedDataAccess.Client;
namespace Sige.Pagos.Repositories;
public class OraclePagoRepository : IPagoRepository {
 private static async Task<List<Pago>> Query(string where="",params object[] args){await using var c=await Db.Open();using var cmd=Db.Cmd(c,"SELECT ID,GASTO_ID,DEPARTAMENTO_ID,MONTO,METODO,COMPROBANTE,FECHA_PAGO,ESTADO FROM PAGOS "+where+" ORDER BY ID",args);using var rd=await cmd.ExecuteReaderAsync();var list=new List<Pago>();while(await rd.ReadAsync())list.Add(new Pago{Id=Convert.ToInt32(rd.GetDecimal(0)),GastoComunId=Convert.ToInt32(rd.GetDecimal(1)),DepartamentoId=Convert.ToInt32(rd.GetDecimal(2)),Monto=rd.GetDecimal(3),MetodoPago=(rd.IsDBNull(4) ? "" : rd.GetString(4)),NumeroComprobante=(rd.IsDBNull(5) ? "" : rd.GetString(5)),FechaPago=DateTime.SpecifyKind(rd.GetDateTime(6),DateTimeKind.Utc),Estado=(rd.IsDBNull(7) ? "" : rd.GetString(7))});return list;}
 public async Task<IEnumerable<Pago>> GetAllAsync()=>await Query();
 public async Task<Pago?> GetByIdAsync(int id)=>(await Query("WHERE ID=:p0",id)).FirstOrDefault();
 private static async Task<Pago> Insert(OracleConnection c,Pago e){e.Id=await Db.Insert(c,"INSERT INTO PAGOS(GASTO_ID,DEPARTAMENTO_ID,MONTO,METODO,COMPROBANTE,FECHA_PAGO,ESTADO) VALUES(:p0,:p1,:p2,:p3,:p4,:p5,:p6)",e.GastoComunId,e.DepartamentoId,e.Monto,e.MetodoPago,e.NumeroComprobante,e.FechaPago,e.Estado);return e;}
 public async Task<Pago> CreateAsync(Pago e){await using var c=await Db.Open();using var tx=c.BeginTransaction();await ValidatePayment(c,e);await Insert(c,e);await Db.Exec(c,"UPDATE GASTOS SET ESTADO='Pagado' WHERE ID=:p0",e.GastoComunId);tx.Commit();return e;}
 public async Task<bool> UpdateAsync(Pago e){await using var c=await Db.Open();throw new InvalidOperationException("Use anulación administrativa fuera de este flujo");}
 public async Task<bool> DeleteAsync(int id){await using var c=await Db.Open();throw new InvalidOperationException("No se eliminan pagos registrados");}
 public async Task<IEnumerable<Pago>> GetByDepartamentoAsync(int departamentoId)=>await Query("WHERE DEPARTAMENTO_ID=:p0",departamentoId);
 public async Task<Pago?> GetByComprobanteAsync(string numeroComprobante)=>(await Query("WHERE COMPROBANTE=:p0",numeroComprobante)).FirstOrDefault();
 public async Task<bool> ExistePagoConfirmadoPorGastoAsync(int gastoComunId)=>(await Query("WHERE GASTO_ID=:p0 AND ESTADO='Confirmado'",gastoComunId)).Count>0;
 private static async Task ValidatePayment(OracleConnection c,Pago e){
  using var cmd=Db.Cmd(c,"SELECT DEPARTAMENTO_ID,MONTO,ESTADO FROM GASTOS WHERE ID=:p0 FOR UPDATE",e.GastoComunId);using var rd=await cmd.ExecuteReaderAsync();
  if(!await rd.ReadAsync() || rd.GetDecimal(0)!=e.DepartamentoId || rd.GetDecimal(1)!=e.Monto || rd.GetString(2)=="Pagado")throw new InvalidOperationException("Cobro inexistente, monto incorrecto o ya pagado");
  rd.Close();if(Convert.ToInt32(await Db.Scalar(c,"SELECT COUNT(*) FROM WEBPAY_TX WHERE GASTO_ID=:p0 AND ESTADO IN ('CREANDO','PENDIENTE','REVISION')",e.GastoComunId))>0)throw new InvalidOperationException("Hay una transacción Webpay pendiente");
 }
}
