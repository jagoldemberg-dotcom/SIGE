#!/usr/bin/env python3
"""Mide latencia, throughput, errores y CPU/RAM Docker. Ejecutar en el host de Docker QA."""
import argparse, concurrent.futures, datetime, getpass, json, math, pathlib, statistics, subprocess, threading, time, urllib.request, urllib.error
p=argparse.ArgumentParser();p.add_argument('--base',default='http://localhost:4200');p.add_argument('--label',required=True);p.add_argument('--project',default='sige-qa');p.add_argument('--role',choices=['ADMIN','RESIDENTE'],default='RESIDENTE');p.add_argument('--n',type=int,default=200);p.add_argument('--workers',type=int,default=10);p.add_argument('--out',default='qa/results');a=p.parse_args()
token=getpass.getpass('JWT interno '+a.role+': ');stop=threading.Event();samples=[];errors=[]
def sample():
 while not stop.is_set():
  try:
   out=subprocess.check_output(['docker','stats','--no-stream','--format','{{json .}}'],text=True,timeout=15)
   for line in out.splitlines():
    d=json.loads(line)
    if d.get('Name','').startswith(a.project+'-'):samples.append({'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'name':d.get('Name'),'cpu':d.get('CPUPerc'),'memory':d.get('MemUsage'),'memory_pct':d.get('MemPerc')})
  except Exception as e:errors.append(type(e).__name__)
  stop.wait(1)
def request(i):
 path=['/api/data/gastos-comunes','/api/data/reservas','/api/data/espacios-comunes','/api/data/incidencias'][i%4];start=time.perf_counter();code=0
 try:
  with urllib.request.urlopen(urllib.request.Request(a.base.rstrip('/')+path,headers={'Authorization':'Bearer '+token}),timeout=30) as r:code=r.status;r.read()
 except urllib.error.HTTPError as e:code=e.code
 except Exception:pass
 return {'path':path,'status':code,'ms':(time.perf_counter()-start)*1000}
for i in range(12):request(i)
thread=threading.Thread(target=sample);thread.start();start=time.perf_counter()
with concurrent.futures.ThreadPoolExecutor(max_workers=a.workers) as pool:results=list(pool.map(request,range(a.n)))
seconds=time.perf_counter()-start;stop.set();thread.join();times=sorted(x['ms'] for x in results);ok=sum(x['status']==200 for x in results)
report={'label':a.label,'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'requests':a.n,'concurrency':a.workers,'seconds':seconds,'mean_ms':statistics.mean(times),'p95_ms':times[max(0,math.ceil(.95*len(times))-1)],'max_ms':max(times),'successful':ok,'error_pct':100*(len(times)-ok)/len(times),'successful_req_s':ok/seconds,'target_mean_ms':500,'resources':samples,'resource_errors':errors,'raw_requests':results}
out=pathlib.Path(a.out);out.mkdir(exist_ok=True,parents=True);file=out/('perf-'+a.label+'.json');file.write_text(json.dumps(report,indent=2));print(json.dumps({k:v for k,v in report.items() if k not in ('resources','raw_requests')},indent=2));print('Evidencia:',file,'muestras CPU/RAM:',len(samples))
