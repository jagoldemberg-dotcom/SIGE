# Guía de QA — Semana 8

## Importante
Las versiones son reproducibles por configuración: `SIGE-V2-QA-FALLAS.zip` activa defectos intencionales en validación del aforo, formato de período y prorrateo. No es una evidencia de fallas halladas espontáneamente: son defectos sembrados para laboratorio, junto a defectos reales detectados por revisión de código. `SIGE-V2-INTEGRADO.zip` desactiva esas ramas y aplica los índices. No subir QA a una URL pública ni usar su base con datos reales. No se desactiva JWT ni autorización, ni se inventan resultados. Los reportes se producen cuando ejecutes los scripts.

## 1. Preparar ambiente aislado
Recomendación: Mac con Docker Desktop, 8 GB o más asignados y espacio suficiente; o EC2 separada. En la EC2 actual detener temporalmente los servicios de producción si necesitas RAM, sin eliminar datos. Desde el Mac:
```bash
mkdir -p ~/Documents/sige-qa-antes ~/Documents/sige-qa-despues
unzip ~/Downloads/SIGE-V2-QA-FALLAS.zip -d ~/Documents/sige-qa-antes
unzip ~/Downloads/SIGE-V2-INTEGRADO.zip -d ~/Documents/sige-qa-despues
cd ~/Documents/sige-qa-antes/sige
bash scripts/init-env.sh
COMPOSE_PARALLEL_LIMIT=1 docker compose -p sige-qa -f compose.yaml -f compose.local.yaml build
COMPOSE_PARALLEL_LIMIT=2 docker compose -p sige-qa -f compose.yaml -f compose.local.yaml up -d --no-build
docker compose -p sige-qa ps -a
```
QA tiene puerto loopback 4200 y no expone Oracle. Si usas EC2, ejecuta los mismos comandos en ella con proyecto `sige-qa` y abre un túnel desde el Mac: `ssh -i ~/Downloads/sige.pem -N -L 4200:127.0.0.1:4200 ubuntu@54.159.38.151`. No abrir 4200 en Security Group. El frontend local v1 debe estar detenido para liberar el puerto de tu Mac. Acceder `http://localhost:4200/` en el navegador.

## 2. Obtener JWT interno sin exponerlo
Iniciar sesión desde tres ventanas de incógnito/perfiles separados. En Chrome DevTools → Network, seleccionar `POST /api/auth/exchange` → Response → copiar el valor de `token` (NO `accessToken` de Microsoft). Los tokens expiran a los 15 minutos; preparar las pruebas antes de copiarlos. Pegarlos solamente en las solicitudes ocultas del script, nunca en chat ni GitHub. No hacer captura de ese valor.

## 3. Ejecutar pruebas funcionales reales (antes)
```bash
python3 qa/test_api.py --label antes --confirm-qa
```
El script crea datos de QA con sufijo aleatorio. Guarda `qa/results/antes.json` con HTTP, resultado, duración y casos bloqueados, sin guardar tokens. En versión sembrada se esperan QA-D01 (400 esperado, DB devuelve 409), QA-D02 (400 esperado, puede crear período BAD) y QA-D03 (101 CLP esperado, devuelve 100). El resto debe evaluarse con el resultado real; si hay más fallos, registrarlos y corregir. `F04-WEB` y F08 quedan BLOCKED en la suite: el primero requiere prueba humana sandbox, el segundo no está en alcance confirmado.

## 4. Medir rendimiento antes
Cargar dataset de 5000 reservas históricas canceladas idéntico para ambas fases, solo en la BD descartable.
```bash
# Para cargar scripts de QA, copiar al contenedor y ejecutarlos.
docker compose -p sige-qa cp qa/load-performance.sql oracle:/tmp/load-performance.sql
docker compose -p sige-qa cp qa/performance.sql oracle:/tmp/performance.sql
docker compose -p sige-qa exec -T oracle bash -c 'sqlplus -L -s /nolog <<SQL
CONNECT SIGE/"${APP_USER_PASSWORD}"@//localhost:1521/FREEPDB1
@/tmp/load-performance.sql
SQL'
docker compose -p sige-qa exec -T oracle bash -c 'sqlplus -L -s /nolog <<SQL
CONNECT SIGE/"${APP_USER_PASSWORD}"@//localhost:1521/FREEPDB1
@/tmp/performance.sql
SQL' | tee qa/results/sql-antes.txt
python3 qa/performance.py --label antes --project sige-qa --n 200 --workers 10
```
El script pide JWT interno RESIDENTE por defecto, usa cuatro endpoints reales a través de BFF, registra todas las latencias, p95, media, máximo, porcentaje de errores, solicitudes exitosas/s y muestras CPU/RAM de Docker. Ejecutarlo desde el host de Docker (si es EC2, el endpoint `http://localhost:4200` también funciona por el host). No cambiar cantidad de solicitudes, concurrencia, datos, host ni recursos en comparación. Repetir 3 veces si hay variabilidad y reportar mediana; el objetivo del plan de calidad original es media <500 ms. Si no se cumple, registrar y ajustar; no prometer mejora automática. La consulta SQL comprueba existencia de índices y plan de ejecución.

## 5. Aplicar correcciones y repetir
Conservar datos y .env de QA para regresión y comparación; para rendimiento, usar snapshot del mismo dataset antes de aplicar la corrección, medir antes de crear nuevos fixtures funcionales. Con ambos directorios en el mismo host:
```bash
cd ~/Documents/sige-qa-antes/sige
docker compose -p sige-qa -f compose.yaml -f compose.local.yaml stop
cp .env ~/Documents/sige-qa-despues/sige/.env
mkdir -p ~/Documents/sige-qa-despues/sige/qa/results
cp qa/results/* ~/Documents/sige-qa-despues/sige/qa/results/
cd ~/Documents/sige-qa-despues/sige
COMPOSE_PARALLEL_LIMIT=1 docker compose -p sige-qa -f compose.yaml -f compose.local.yaml build
docker compose -p sige-qa -f compose.yaml -f compose.local.yaml run --rm migrate
COMPOSE_PARALLEL_LIMIT=2 docker compose -p sige-qa -f compose.yaml -f compose.local.yaml up -d --no-build
# Medir primero, mismos registros que antes; índices aplicados por migrate.
python3 qa/performance.py --label despues --project sige-qa --n 200 --workers 10
docker compose -p sige-qa exec -T oracle bash -c 'sqlplus -L -s /nolog <<SQL
CONNECT SIGE/"${APP_USER_PASSWORD}"@//localhost:1521/FREEPDB1
@/tmp/performance.sql
SQL' | tee qa/results/sql-despues.txt
# luego regresión funcional (nuevos fixtures sin tocar los anteriores)
python3 qa/test_api.py --label despues --confirm-qa
python3 qa/compare.py qa/results/antes.json qa/results/despues.json qa/results/perf-antes.json qa/results/perf-despues.json > qa/results/comparacion.md
```
Si el contenedor Oracle fue recreado, volver a copiar performance.sql antes de ejecutar. Las tres fallas sembradas deberán pasar, pero solo marcar resueltas cuando el reporte real lo confirme. El log de cada fase se adjunta a GitHub sin secretos. QA_DEFECTS solo modifica validación de tres casos e índices. No publicar el entorno defectuoso.

## 6. Pruebas unitarias
```bash
bash qa/unit.sh
```
La suite original incluye Vitest (NestJS) y xUnit (.NET); se adaptaron casos de usuarios, fechas y prorrateo. La meta de 60 aprobadas proviene del plan anterior, contabilizar resultados reales de los logs, no asumir. Si alguna falla, incluir evidencia, parche y reejecución.

## 7. Pruebas manuales y evidencias (capturas)
- M01: Login ADMIN, RESIDENTE, CONSERJE. Capturar menú y nombre/rol, no token.
- M02: ADMIN crea usuario con ObjectID válido de una nueva cuenta B2C; inicia sesión y después desactiva. Intento posterior debe denegarse. No desactivar las tres cuentas base; utilizar otra cuenta. Probar URL/API no permitida desde RESIDENTE. Confirmar expiración tras 15 min.
- M03: Administrador crea espacio con horario, residente consulta disponibilidad, reserva con aforo válido, prueba solapamiento y aforo; con deuda vencida, recibe bloqueo. Capturar errores QA-D01/02/03 y regresión.
- M04: Generar cobros y consultar historial, revisar total CLP; registrar pago manual como ADMIN, luego verificar mora. Para Webpay utilizar entorno público de QA dedicado con HTTPS, configurar credenciales sandbox y callback; no publicar la versión con fallas. Usar tarjetas de prueba oficiales, ejecutar aprobado y rechazo, verificar registro de `WEBPAY_TX` y `PAGOS`, monto y estado en `GASTOS`; retornar sin datos de tarjeta en capturas. Reintentar confirmación y verificar que no haya doble pago. No usar tarjetas reales.
- M05: Residente crea incidencia; conserje cambia estado; residente recibe notificación.
- M06: ADMIN publica aviso; residente consulta notificaciones; comprobar persistencia tras reinicio de ms-anuncios y recarga de navegador.
- M07: CONSERJE registra visita, proveedor, encomienda; residente recibe notificación de encomienda, no accede a bitácora completa.
- M08: Probar navegación, formularios obligatorios, mensajes de error, recarga y visualización en móvil. No confundir responsive con app nativa. Registrar resultado y observaciones.
- M09: Mostrar `docker compose ps -a`, Gateway UP, SQLPlus tablas y consulta de filas. Verificar puertos 80/443, no abrir internos. Captura de health HTTPS.
- M10: Capturar consola QA antes/después, `docker stats`, reporte p95 y SQL EXPLAIN PLAN. Los archivos JSON son la evidencia principal, las capturas la complementan.

## 8. Registro de fallas no previstas
ID, fecha UTC, versión/commit, Fxx, caso, pasos, resultado esperado/real, evidencia, gravedad (crítica/alta/media/baja), impacto, dueño, corrección/commit y resultado de regresión. Si el defecto es crítico (auth, corrupción, pérdida de datos), detener entrega; alta si regla de negocio central falla; media si afecta validación/UX sin pérdida; baja si estética. El impacto debe explicar usuarios y procesos afectados. No declarar éxito hasta revisar reportes reales.
