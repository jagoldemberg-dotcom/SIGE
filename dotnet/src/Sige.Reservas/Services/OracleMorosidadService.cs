namespace Sige.Reservas.Services;
public class OracleMorosidadService : IMorosidadService {
 public async Task<bool> EsMorosoAsync(int departamentoId){await using var c=await Db.Open();return Convert.ToInt32(await Db.Scalar(c,"SELECT COUNT(*) FROM GASTOS WHERE DEPARTAMENTO_ID=:p0 AND (ESTADO='Moroso' OR (ESTADO='Pendiente' AND VENCIMIENTO<SYS_EXTRACT_UTC(SYSTIMESTAMP)))",departamentoId))>0;}
}
