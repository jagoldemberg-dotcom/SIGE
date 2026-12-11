# SIGE 2 — despliegue en AWS EC2 (actualización del MVP)

## 1. Estado y requisitos
Base: SIGE-MVP-B2C-ORACLE-FIX502 + ms-sige.zip. Se conserva el inicio B2C, Caddy y el esquema `SIGE.USUARIOS`. La versión exacta que está en tu EC2 no fue adjuntada; se reconstruye desde el ZIP anterior y se incorpora la corrección conocida de Auth.csproj. No hay secretos incluidos. La nueva versión necesita validación en EC2: el entorno de generación no dispone de Docker, Oracle, .NET ni Maven y no pudo acceder a npm. No publicar como producción definitiva hasta completar QA.

Instancia existente: Ubuntu 24.04, t3.large 8 GiB, 40 GiB gp3, Elastic IP 54.159.38.151, dominio `sige.54-159-38-151.sslip.io`. Comprobar antes que la IP siga asociada. SSH restringido a tu IP; TCP 80/443 públicos. Solo frontend publicado; 1521, 3001 y 8080 internos. Recomendación si falta RAM/disco: ampliar recursos dentro del presupuesto o construir secuencialmente. Evitar ejecutar QA y producción a la vez en esta EC2.

## 2. Desde el Mac: transferir el ZIP corregido
```bash
scp -i ~/Downloads/sige.pem ~/Downloads/SIGE-V2-INTEGRADO.zip ubuntu@54.159.38.151:/home/ubuntu/
ssh -i ~/Downloads/sige.pem ubuntu@54.159.38.151
```

## 3. Dentro de EC2: respaldar versión y volumen
```bash
cd /home/ubuntu/sige
docker compose ps
free -h; df -h /; docker system df
# Verificar que el volumen de Oracle corresponde a este nombre antes de seguir:
docker inspect $(docker compose ps -q oracle) --format '{{range .Mounts}}{{println .Name .Destination}}{{end}}'
mkdir -p ~/sige-backups
chmod 700 ~/sige-backups
# Respaldar código y .env fuera del repo, solo local al servidor.
cp -a ~/sige ~/sige-backups/sige-v1
chmod 600 ~/sige-backups/sige-v1/.env
# Parar todos los contenedores, incluida Oracle, para snapshot consistente.
docker compose stop
# Sustituir sige_oracle_data si docker inspect indicó otro nombre.
docker run --rm -v sige_oracle_data:/source:ro -v "$HOME/sige-backups:/backup" alpine sh -c 'cd /source && tar -czf /backup/oracle-v1.tgz .'
sudo chmod 600 ~/sige-backups/oracle-v1.tgz
ls -lh ~/sige-backups/oracle-v1.tgz
```
No ejecutar `down -v` ni `docker volume prune`. El respaldo de volumen requiere Oracle detenida. El tar contiene datos: mantener privado.

## 4. Instalar archivos sin perder la configuración
```bash
cd ~
mkdir -p sige-v2-stage
unzip SIGE-V2-INTEGRADO.zip -d sige-v2-stage
cp ~/sige/.env ~/sige-v2-stage/sige/.env
chmod 600 ~/sige-v2-stage/sige/.env
# Usar el nombre de proyecto Docker original para reutilizar volúmenes.
mv ~/sige ~/sige-v1-retirado
mv ~/sige-v2-stage/sige ~/sige
cd ~/sige
# Revisar sin imprimir secretos
 grep '^DOMAIN=' .env
 docker compose -p sige config --quiet
```
No ejecutar init-env en una actualización: cambiaría credenciales del Oracle existente. Si es instalación nueva, `bash scripts/init-env.sh`, configurar DOMAIN, y continuar.

## 5. Configurar Webpay de integración (opcional para levantar; necesario F04 online)
En `.env` agregar, con valores de integración de Transbank Developers (no credenciales de producción):
```
WEBPAY_COMMERCE_CODE=<codigo de comercio de integración>
WEBPAY_API_KEY=<llave de integración>
WEBPAY_RETURN_URL=https://sige.54-159-38-151.sslip.io/api/webpay/return
```
Consultar https://transbankdevelopers.com/documentacion/webpay-plus y https://transbankdevelopers.com/referencia/webpay. El servicio usa el host fijo `webpay3gint.transbank.cl` y REST v1.2; no acepta pagos reales. Sin credenciales responde 503 al iniciar un pago. El retorno GET/POST solo redirige al frontend, que solicita confirmación autenticada. La API valida orden, sesión, monto, estado y código de respuesta del proveedor; no confía en datos de la UI. Una respuesta incierta conserva la transacción en REVISION; no repetir pago sin reconciliarla. Reembolso/anulación financiera real y reconciliación automática de transacciones abandonadas no implementados.

## 6. Compilar y desplegar
```bash
cd ~/sige
# Compilar secuencialmente para reducir picos de memoria (no imprime .env).
COMPOSE_PARALLEL_LIMIT=1 docker compose -p sige build
# Arrancar Oracle existente y migración aditiva; no borra usuarios.
docker compose -p sige up -d oracle
docker compose -p sige up migrate
# El migrate debe terminar con código 0; si falla, revisar antes de seguir.
docker compose -p sige ps -a
docker compose -p sige logs --tail=100 migrate
# Levantar servicios
COMPOSE_PARALLEL_LIMIT=2 docker compose -p sige up -d --no-build
docker compose -p sige ps -a
```
Esperado: `oracle` healthy, `migrate` Exited (0), 12 contenedores de aplicación (frontend + BFF + auth + nueve de negocio) Up. Docker Compose detecta el estado del migrador, no debe mantenerse en ejecución. Si hay cambio de versión de la migración, volver a ejecutarla con `docker compose -p sige run --rm migrate` (idempotente sobre el esquema original). No usar `compose.local.yaml` en producción.

## 7. Validar
```bash
curl -i https://sige.54-159-38-151.sslip.io/api/health
docker compose logs --tail=100 frontend
docker compose logs --tail=80 ms-usuarios ms-gastos-comunes ms-reservas ms-pagos
docker compose exec oracle sqlplus SIGE@//localhost:1521/FREEPDB1
```
En SQLPlus, introducir la contraseña de `ORACLE_APP_PASSWORD` localmente. Consultar:
```sql
SELECT TABLE_NAME FROM USER_TABLES ORDER BY TABLE_NAME;
SELECT ID,NOMBRE,ROL,ACTIVO FROM USUARIOS ORDER BY ID;
SELECT * FROM SIGE_MIGRATIONS;
SELECT ID,UNIT_NUMBER,RESIDENT_ID FROM APARTMENTS;
SELECT COUNT(*) FROM GASTOS;
EXIT;
```
Iniciar sesión con las tres cuentas B2C ya creadas. `Gateway` (ADMIN) debe mostrar nueve servicios UP. Crear un anuncio desde ADMIN, consultar notificaciones desde RESIDENTE; registrar una incidencia y cambiar estado desde CONSERJE; generar cobro, crear reserva y probar el bloqueo por morosidad. Reiniciar un servicio (`docker compose restart ms-anuncios`), actualizar la pantalla y comprobar persistencia. Tomar evidencias con datos ficticios, sin tokens ni claves. Los datos de prueba de Oracle se insertan una sola vez por migración; no viven en frontend ni backend. Los registros antiguos de v1 de los módulos simulados no se pueden migrar porque nunca se guardaron en Oracle.

## 8. Microsoft B2C (sin cambios si sigue el mismo dominio)
Tenant `duoc2026cngrupo4.onmicrosoft.com`, flujo `B2C_1_sige_login`, `SIGE-SPA` debe tener `http://localhost:4200/` y `https://sige.54-159-38-151.sslip.io/` como URI SPA. `SIGE-API` scope `https://duoc2026cngrupo4.onmicrosoft.com/sige-api/access_as_user`. Los IDs ya están en `.env.example`. No crear secretos SPA. Los roles en `USUARIOS` son `ADMIN`, `RESIDENTE`, `CONSERJE`. Para crear un usuario real: primero cuenta local en B2C; luego ADMIN crea registro SIGE con su Object ID. El CRUD de SIGE no crea contraseñas ni cuentas en B2C. Cambiar/desactivar usuario obliga a nuevo login; BFF revalida estado/rol en cada operación de negocio.

## 9. Rollback
Si falla un servicio, no borrar volúmenes. Revisar `docker compose logs --tail=120 <servicio>` y espacio. Para volver temporalmente a v1 (migración aditiva no rompe tabla USUARIOS):
```bash
cd ~/sige; docker compose -p sige stop
cd ~/sige-v1-retirado; docker compose -p sige up -d
```
Si se necesita restaurar exactamente la BD previa, detener todos los contenedores y pedir al DBA revisar el respaldo; no sobrescribir un volumen con Oracle en ejecución. No restaurar sobre datos nuevos sin copia. Credenciales y backups no van a GitHub.
