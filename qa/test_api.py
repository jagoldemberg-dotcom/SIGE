#!/usr/bin/env python3
"""Pruebas HTTP reales, sin escribir tokens al reporte. Solo base QA descartable."""
import argparse, concurrent.futures, datetime as dt, getpass, json, os, pathlib, time, urllib.request, urllib.error, urllib.parse, uuid
from zoneinfo import ZoneInfo
p=argparse.ArgumentParser();p.add_argument('--base',default='http://localhost:4200');p.add_argument('--label',required=True);p.add_argument('--out',default='qa/results');p.add_argument('--confirm-qa',action='store_true');a=p.parse_args()
if not a.confirm_qa: p.error('Solo en BD aislada de QA. Usa --confirm-qa para confirmar.')
base=a.base.rstrip('/');out=pathlib.Path(a.out);out.mkdir(parents=True,exist_ok=True)
tokens={role:getpass.getpass(f'JWT interno SIGE {role} (no se guarda): ') for role in ['ADMIN','RESIDENTE','CONSERJE']}
records=[];tag=uuid.uuid4().hex[:8]; root='/api/data/'
def req(method,path,role='ADMIN',body=None):
 headers={'Accept':'application/json'}
 if role:headers['Authorization']='Bearer '+tokens.get(role,role)
 if body is not None:headers['Content-Type']='application/json'
 r=urllib.request.Request(base+path,data=json.dumps(body).encode() if body is not None else None,headers=headers,method=method)
 t=time.perf_counter()
 try:
  with urllib.request.urlopen(r,timeout=65) as res: code=res.status;raw=res.read()
 except urllib.error.HTTPError as e: code=e.code;raw=e.read()
 except Exception as e:return 0,{'transport':type(e).__name__},round((time.perf_counter()-t)*1000,2)
 try:data=json.loads(raw) if raw else None
 except Exception:data=None
 return code,data,round((time.perf_counter()-t)*1000,2)
def case(id,desc,method,path,expected,role='ADMIN',body=None,check=None):
 code,data,ms=req(method,path,role,body);success=code in ([expected] if isinstance(expected,int) else expected) and (check is None or check(data))
 rec={'id':id,'descripcion':desc,'metodo':method,'ruta':path.split('?')[0],'rol':role or 'SIN TOKEN','esperado':expected,'http':code,'ms':ms,'resultado':'PASS' if success else 'FAIL'};records.append(rec);print(f"{id}: {rec['resultado']} HTTP={code}, {ms} ms | {desc}",flush=True);return data if success else None
def skip(id,desc):records.append({'id':id,'descripcion':desc,'resultado':'BLOCKED'});print(id,'BLOCKED',desc,flush=True)
def fixture(path,body):
 status,data,_=req('POST',root+path,'ADMIN',body)
 if status not in (200,201) or not isinstance(data,dict) or 'id' not in data:raise RuntimeError(f'Fixture {path}: HTTP {status}. Revisar servicios antes de seguir.')
 return data['id']
try:
 case('SM01','Health público','GET','/api/health',200,None,check=lambda x:x.get('status')=='UP')
 for role in tokens:case('AUTH-'+role,'Login B2C y rol interno','GET','/api/me',200,role,check=lambda x,r=role:x.get('role')==r)
 case('SEC01','Rechazar petición sin token','GET',root+'usuarios',401,None)
 case('SEC02','Rechazar token inválido','GET',root+'usuarios',401,'invalid')
 case('SEC03','Residente no administra usuarios','GET',root+'usuarios',403,'RESIDENTE')
 case('SEC04','Conserje no administra usuarios','POST',root+'usuarios',403,'CONSERJE',{})
 case('SM02','Nueve microservicios saludables','GET',root+'health-services',200,check=lambda x:len(x)==9 and all(v=='UP' for v in x.values()))
 user=case('F01-01','Crear identidad de prueba en Oracle','POST',root+'usuarios',201,body={'entraOid':str(uuid.uuid4()),'name':'QA '+tag,'email':tag+'@sige.example','role':'RESIDENTE'})
 if user:
  uid=user['id'];case('F01-02','Modificar nombre y rol','PATCH',root+f'usuarios/{uid}',200,body={'name':'QA editado '+tag,'role':'CONSERJE'},check=lambda x:x['role']=='CONSERJE')
  case('F01-03','Desactivar usuario sin borrar historial','DELETE',root+f'usuarios/{uid}',204)
  case('F01-04','Persistencia de desactivación','GET',root+f'usuarios/{uid}',200,check=lambda x:x['active'] is False)
 else:
  for i in range(2,5):skip(f'F01-0{i}','Fixture de usuario no creada')
 # new departments, no hardcoded IDs; avoid impact on real seeded users
 dept1=fixture('departamentos',{'number':'A'+tag,'floor':1});dept2=fixture('departamentos',{'number':'B'+tag,'floor':2});dept3=fixture('departamentos',{'number':'C'+tag,'floor':2})
 case('DEP01','Consultar departamento persistido','GET',root+f'departamentos/{dept1}',200,check=lambda x:x['id']==dept1)
 case('DEP02','Unidad duplicada','POST',root+'departamentos',409,body={'number':'A'+tag,'floor':1})
 sp=fixture('espacios-comunes',{'nombre':'QA '+tag,'descripcion':'Prueba','aforoMaximo':5,'costoReserva':0,'activo':True,'horaInicio':9,'horaFin':23})
 case('QA-D01','Aforo cero debe rechazarse en validación HTTP 400','POST',root+'espacios-comunes',400,body={'nombre':'Inválido '+tag,'descripcion':'QA','aforoMaximo':0,'costoReserva':0,'activo':True,'horaInicio':9,'horaFin':23})
 tomorrow=dt.datetime.now(ZoneInfo('America/Santiago')).date()+dt.timedelta(days=2)
 def iso(h):return dt.datetime.combine(tomorrow,dt.time(h),ZoneInfo('America/Santiago')).astimezone(dt.timezone.utc).isoformat().replace('+00:00','Z')
 def res(dept,h1=12,h2=13,num=3):return {'espacioComunId':sp,'departamentoId':dept,'fechaInicio':iso(h1),'fechaFin':iso(h2),'asistentes':num}
 past=(dt.datetime.now(dt.timezone.utc)-dt.timedelta(days=1)).isoformat();future=(dt.datetime.now(dt.timezone.utc)+dt.timedelta(days=90)).isoformat();period=dt.date.today().strftime('%Y-%m')
 def gasto(dept,per=period,amount=10000,fecha=future):return {'departamentoId':dept,'periodo':per,'porcentajeProrrateo':50,'montoAsignado':amount,'fechaVencimiento':fecha,'estado':'Pendiente'}
 debt=fixture('gastos-comunes',gasto(dept2,fecha=past))
 case('CP01','Bloqueo por deuda vencida (no hardcode)','POST',root+'reservas',409,body=res(dept2))
 case('F02-01','Aforo superior al máximo','POST',root+'reservas',400,body=res(dept1,num=6))
 case('F02-02','Fuera del horario','POST',root+'reservas',400,body=res(dept1,6,7))
 case('F02-03','Fin anterior al inicio','POST',root+'reservas',400,body=res(dept1,14,13))
 avail=urllib.parse.urlencode({k:v for k,v in res(dept1).items() if k!='departamentoId'})
 case('F02-04','Consultar disponibilidad','GET',root+'reservas/disponibilidad?'+avail,200,check=lambda x:x['disponible'] is True)
 valid=case('F02-05','Reserva válida','POST',root+'reservas',201,body=res(dept1))
 case('CP02','Rechazo de solapamiento','POST',root+'reservas',409,body=res(dept3))
 case('F02-06','Disponibilidad ocupada','GET',root+'reservas/disponibilidad?'+avail,200,check=lambda x:x['disponible'] is False)
 if valid:case('F02-07','Cancelar reserva','PATCH',root+f"reservas/{valid['id']}/estado",204,body={'estado':'Cancelada'})
 else:skip('F02-07','No se creó reserva válida')
 case('F02-08','Bloquear reserva de otro departamento','POST',root+'reservas',403,'RESIDENTE',res(dept1))
 # concurrency: the second must fail, never two confirmed rows
 with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool: responses=list(pool.map(lambda dep:req('POST',root+'reservas','ADMIN',res(dep,15,16)),[dept1,dept3]))
 codes=sorted(x[0] for x in responses);records.append({'id':'F02-09','descripcion':'Dos solicitudes concurrentes, un único ganador','esperado':[201,409],'http':codes,'resultado':'PASS' if codes==[201,409] else 'FAIL'});print('F02-09',codes,flush=True)
 case('QA-D02','Rechazar período no YYYY-MM','POST',root+'gastos-comunes',400,body=gasto(dept1,'BAD'))
 pr={'periodo':'2031-01','montoTotalEdificio':101,'fechaVencimiento':future,'departamentos':[{'departamentoId':dept1,'porcentajeProrrateo':50},{'departamentoId':dept3,'porcentajeProrrateo':50}]}
 case('QA-D03','Prorrateo conserva total de 101 CLP','POST',root+'gastos-comunes/prorrateo',200,body=pr,check=lambda x:len(x)==2 and sum(y['montoAsignado'] for y in x)==101)
 pr['periodo']='2031-02';pr['departamentos'][0]['porcentajeProrrateo']=40
 case('F03-01','Porcentajes no suman 100','POST',root+'gastos-comunes/prorrateo',400,body=pr)
 case('F03-02','Residente solo ve sus cobros','GET',root+'gastos-comunes',200,'RESIDENTE',check=lambda x:all(y['departamentoId'] not in (dept1,dept2,dept3) for y in x))
 case('F04-01','Monto pago no coincide con cobro','POST',root+'pagos',409,body={'gastoComunId':debt,'departamentoId':dept2,'monto':1,'metodoPago':'Transferencia','numeroComprobante':'BAD-'+tag})
 payment={'gastoComunId':debt,'departamentoId':dept2,'monto':10000,'metodoPago':'Transferencia','numeroComprobante':'QA-'+tag}
 case('F04-02','Pago manual admin persiste y salda deuda','POST',root+'pagos',201,body=payment)
 case('F04-03','Rechazo duplicado de pago','POST',root+'pagos',409,body=payment)
 case('F04-04','Gasto actualizado a Pagado','GET',root+f'gastos-comunes/{debt}',200,check=lambda x:x['estado']=='Pagado')
 case('F04-05','Morosidad levantada después del pago','POST',root+'reservas',201,body=res(dept2,16,17))
 case('F04-06','Residente no puede registrar pago manual','POST',root+'pagos',403,'RESIDENTE',payment)
 skip('F04-WEB','Pasarela sandbox: completar manualmente pago aprobado, rechazado y retorno; no se inventa resultado')
 incident=case('F05-01','Registrar ticket','POST',root+'incidencias',201,'RESIDENTE',{'title':'QA '+tag,'description':'Prueba seguimiento'})
 if incident:case('F05-02','Conserje actualiza estado','PATCH',root+f"incidencias/{incident['id']}",200,'CONSERJE',{'status':'IN_PROGRESS'},check=lambda x:x['status']=='IN_PROGRESS')
 else:skip('F05-02','Ticket no creado')
 case('F05-03','Residente consulta sus tickets','GET',root+'incidencias',200,'RESIDENTE',check=lambda x:any(y['title']=='QA '+tag for y in x))
 ann=case('F06-01','Publicación de aviso','POST',root+'anuncios',201,body={'title':'Aviso '+tag,'body':'Prueba notificación'})
 case('F06-02','Residente consulta aviso','GET',root+'anuncios',200,'RESIDENTE',check=lambda x:any(y['title']=='Aviso '+tag for y in x))
 case('F06-03','Notificación automática persistente','GET',root+'anuncios/notifications',200,'RESIDENTE',check=lambda x:any(y['title']=='Aviso '+tag for y in x))
 case('F06-04','Residente no publica','POST',root+'anuncios',403,'RESIDENTE',{'title':'No','body':'No'})
 own=case('F07-01','Consultar departamento propio','GET',root+'departamentos',200,'RESIDENTE',check=lambda x:len(x)==1)
 if own:
  apt=own[0]['id']
  for typ in ['VISIT','PROVIDER','PARCEL']:case('F07-'+typ,'Registrar '+typ,'POST',root+'bitacora',201,'CONSERJE',{'type':typ,'details':'QA '+tag,'apartmentId':apt})
  case('F07-02','Notificación de encomienda al residente','GET',root+'anuncios/notifications',200,'RESIDENTE',check=lambda x:any(y['title']=='Encomienda recibida' and tag in y['body'] for y in x))
 else:skip('F07-02','Departamento residente no encontrado')
 case('F07-03','Residente no accede a bitácora','GET',root+'bitacora',403,'RESIDENTE')
 skip('F08','No incluido en MVP; requiere aprobación de alcance')
except Exception as e:
 records.append({'id':'RUN','descripcion':str(e),'resultado':'BLOCKED'});print('Ejecución parcial:',e)
finally:
 report={'etiqueta':a.label,'utc':dt.datetime.now(dt.timezone.utc).isoformat(),'base':base,'totales':{x:sum(i['resultado']==x for i in records) for x in ['PASS','FAIL','BLOCKED']},'casos':records}
 file=out/(a.label+'.json');file.write_text(json.dumps(report,ensure_ascii=False,indent=2));print('Evidencia:',file,report['totales']);
raise SystemExit(1 if any(x['resultado']=='FAIL' or (x['resultado']=='BLOCKED' and x['id'] not in ('F04-WEB','F08')) for x in records) else 0)
