using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;
using System.Text.Json;
using System.Net.Http.Json;
namespace Sige.Pagos.Controllers;
[ApiController, Route("api/pagos/webpay")]
public class WebpayController(IHttpClientFactory clients) : ControllerBase {
 const string Endpoint="https://webpay3gint.transbank.cl/rswebpaytransaction/api/webpay/v1.2/transactions";
 public record StartRequest(int GastoComunId,int DepartamentoId);
 public record CommitRequest(string Token,int DepartamentoId,bool Abort=false);
 private async Task<JsonElement> Call(HttpMethod method,string suffix,object? data=null){
  var code=Environment.GetEnvironmentVariable("WEBPAY_COMMERCE_CODE");var key=Environment.GetEnvironmentVariable("WEBPAY_API_KEY");
  if(string.IsNullOrWhiteSpace(code)||string.IsNullOrWhiteSpace(key))throw new InvalidOperationException("Webpay de integración no configurado");
  using var client=clients.CreateClient();client.Timeout=TimeSpan.FromSeconds(20);using var request=new HttpRequestMessage(method,Endpoint+suffix);request.Headers.Add("Tbk-Api-Key-Id",code);request.Headers.Add("Tbk-Api-Key-Secret",key);if(data!=null)request.Content=JsonContent.Create(data);
  using var response=await client.SendAsync(request);if(!response.IsSuccessStatusCode)throw new HttpRequestException("Webpay no confirmó la operación");return (await response.Content.ReadFromJsonAsync<JsonElement>());
 }
 [HttpPost("start")]
 public async Task<IActionResult> Start(StartRequest req){
  var url=Environment.GetEnvironmentVariable("WEBPAY_RETURN_URL");
  if(!Uri.TryCreate(url,UriKind.Absolute,out var u)||u.Scheme!="https"||string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WEBPAY_COMMERCE_CODE"))||string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WEBPAY_API_KEY")))return StatusCode(503,new {error="Webpay sandbox sin configurar"});
  var order="SIGE"+Guid.NewGuid().ToString("N")[..22];var session=Guid.NewGuid().ToString("N");decimal amount;
  await using var db=await Db.Open();
  using(var tx=db.BeginTransaction()){
   using(var cmd=Db.Cmd(db,"SELECT MONTO,ESTADO FROM GASTOS WHERE ID=:p0 AND DEPARTAMENTO_ID=:p1 FOR UPDATE",req.GastoComunId,req.DepartamentoId))using(var rd=await cmd.ExecuteReaderAsync()){
    if(!await rd.ReadAsync())return NotFound();amount=rd.GetDecimal(0);if(rd.GetString(1)=="Pagado"||amount<=0)return Conflict(new {error="Cobro no pagable"});
   }
   await Db.Exec(db,"INSERT INTO WEBPAY_TX(GASTO_ID,DEPARTAMENTO_ID,MONTO,ORDEN,SESION,ESTADO) VALUES(:p0,:p1,:p2,:p3,:p4,'CREANDO')",req.GastoComunId,req.DepartamentoId,amount,order,session);tx.Commit();
  }
  try{
   var result=await Call(HttpMethod.Post,"",new {buy_order=order,session_id=session,amount,return_url=url});var token=result.GetProperty("token").GetString()!;var payUrl=result.GetProperty("url").GetString()!;
   if(!Uri.TryCreate(payUrl,UriKind.Absolute,out var target)||target.Scheme!="https"||target.Host!="webpay3gint.transbank.cl")throw new InvalidOperationException("URL de pago inválida");
   using(var tx=db.BeginTransaction()){await Db.Exec(db,"UPDATE WEBPAY_TX SET TOKEN=:p0,ESTADO='PENDIENTE' WHERE ORDEN=:p1",token,order);tx.Commit();}return Ok(new {token,url=payUrl});
  }catch{using(var tx=db.BeginTransaction()){await Db.Exec(db,"UPDATE WEBPAY_TX SET ESTADO='REVISION' WHERE ORDEN=:p0",order);tx.Commit();}return StatusCode(502,new {error="No se confirmó el inicio; revisar transacción antes de reintentar"});}
 }
 [HttpPost("commit")]
 public async Task<IActionResult> Commit(CommitRequest req){
  if(string.IsNullOrWhiteSpace(req.Token)||req.Token.Length>200||!System.Text.RegularExpressions.Regex.IsMatch(req.Token,"^[a-zA-Z0-9_-]+$"))return BadRequest();
  await using var db=await Db.Open();using var tx=db.BeginTransaction();int gasto;decimal amount;string order,session,state;
  using(var cmd=Db.Cmd(db,"SELECT GASTO_ID,MONTO,ORDEN,SESION,ESTADO FROM WEBPAY_TX WHERE TOKEN=:p0 AND DEPARTAMENTO_ID=:p1 FOR UPDATE",req.Token,req.DepartamentoId))using(var rd=await cmd.ExecuteReaderAsync()){
   if(!await rd.ReadAsync())return NotFound();gasto=Convert.ToInt32(rd.GetDecimal(0));amount=rd.GetDecimal(1);order=rd.GetString(2);session=rd.GetString(3);state=rd.GetString(4);
  }
  if(state=="AUTORIZADO"||state=="RECHAZADO"){tx.Commit();return Ok(new {estado=state});}
  if(state is not ("PENDIENTE" or "REVISION"))return Conflict();
  JsonElement result;
  try {result=await Call(req.Abort?HttpMethod.Get:HttpMethod.Put,"/"+Uri.EscapeDataString(req.Token));}
  catch {try{result=await Call(HttpMethod.Get,"/"+Uri.EscapeDataString(req.Token));}catch{return StatusCode(502,new {error="Resultado incierto, reintente consulta"});}}
  if(result.GetProperty("buy_order").GetString()!=order||result.GetProperty("session_id").GetString()!=session||result.GetProperty("amount").GetDecimal()!=amount){await Db.Exec(db,"UPDATE WEBPAY_TX SET ESTADO='REVISION' WHERE TOKEN=:p0",req.Token);tx.Commit();return Conflict(new {error="Datos de la transacción no coinciden"});}
  var status=result.GetProperty("status").GetString();var approved=status=="AUTHORIZED"&&result.TryGetProperty("response_code",out var code)&&code.GetInt32()==0;
  if(!approved && status is not ("FAILED" or "REVERSED" or "NULLIFIED")){await Db.Exec(db,"UPDATE WEBPAY_TX SET ESTADO='REVISION' WHERE TOKEN=:p0",req.Token);tx.Commit();return Conflict(new {error="Transacción pendiente de revisión"});}
  if(approved){
   await Db.Scalar(db,"SELECT ID FROM GASTOS WHERE ID=:p0 FOR UPDATE",gasto);
   await Db.Exec(db,"INSERT INTO PAGOS(GASTO_ID,DEPARTAMENTO_ID,MONTO,METODO,COMPROBANTE,FECHA_PAGO,ESTADO) VALUES(:p0,:p1,:p2,'Webpay sandbox',:p3,SYS_EXTRACT_UTC(SYSTIMESTAMP),'Confirmado')",gasto,req.DepartamentoId,amount,order);
   await Db.Exec(db,"UPDATE GASTOS SET ESTADO='Pagado' WHERE ID=:p0",gasto);
  }
  state=approved?"AUTORIZADO":"RECHAZADO";await Db.Exec(db,"UPDATE WEBPAY_TX SET ESTADO=:p0,RESULTADO=:p1 WHERE TOKEN=:p2",state,status??"DESCONOCIDO",req.Token);tx.Commit();return Ok(new {estado=state});
 }
}
