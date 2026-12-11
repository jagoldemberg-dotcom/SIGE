#!/usr/bin/env python3
import json,sys,pathlib
if len(sys.argv)!=5:raise SystemExit('Uso: compare.py antes.json despues.json perf-antes.json perf-despues.json')
before,after,p1,p2=[json.loads(pathlib.Path(p).read_text()) for p in sys.argv[1:]]
a={c['id']:c for c in before['casos']};b={c['id']:c for c in after['casos']}
print('| Caso | Antes | Después |');print('|---|---|---|')
for id in sorted(a.keys()|b.keys()):print(f"| {id} | {a.get(id,{}).get('resultado','NO EJECUTADO')} | {b.get(id,{}).get('resultado','NO EJECUTADO')} |")
print('\n| Indicador | Antes | Después |\n|---|---:|---:|')
for k in ['requests','concurrency','mean_ms','p95_ms','error_pct','successful_req_s','seconds']:print(f"| {k} | {p1[k]:.2f} | {p2[k]:.2f} |")
print('\nMuestras CPU/RAM:',len(p1['resources']),len(p2['resources']),'(consultar datos crudos en JSON).')
print('No comparar pruebas con diferente número de solicitudes, concurrencia, datos o recursos.')
