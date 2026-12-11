# Arquitectura integrada SIGE v2

```mermaid
flowchart TD
  U[Navegador Angular] <-->|OAuth2 PKCE| E[Azure AD B2C]
  U -->|HTTPS 443| F[Caddy / Angular en EC2]
  F --> B[BFF Spring Boot 8080]
  B --> A[ms-auth .NET 8]
  A --> O[(Oracle FREEPDB1 / SIGE)]
  B --> N[5 servicios NestJS 3001]
  B --> D[4 servicios .NET 8 8080]
  N --> O
  D --> O
  D --> W[Webpay sandbox]
  O --> V[Volumen persistente EBS]
```
Se mantiene B2C para autenticación externa; `ms-auth` valida token y emite JWT interno, BFF verifica firma y revalida estado/rol en `ms-usuarios` por petición. Los servicios de negocio solo están expuestos dentro de la red Docker. No hay datos de negocio persistidos en el navegador. La BD compartida es decisión solicitada: simplifica integridad y transacciones, implica acoplamiento; no es un patrón de base de datos independiente por servicio. Las migraciones DDL son centralizadas, idempotentes sobre el esquema anterior. No usar sincronización automática de TypeORM.

| Módulo | Implementación | Ruta pública mediante BFF | Tabla |
|---|---|---|---|
| Usuarios | NestJS | /api/data/usuarios | USUARIOS |
| Departamentos | NestJS | /api/data/departamentos | APARTMENTS |
| Gastos comunes | .NET 8 | /api/data/gastos-comunes | GASTOS |
| Pagos | .NET 8 | /api/data/pagos | PAGOS, WEBPAY_TX |
| Espacios comunes | .NET 8 | /api/data/espacios-comunes | ESPACIOS |
| Reservas | .NET 8 | /api/data/reservas | RESERVAS |
| Anuncios | NestJS | /api/data/anuncios | ANNOUNCEMENTS |
| Incidencias | NestJS | /api/data/incidencias | INCIDENTS |
| Bitácora | NestJS | /api/data/bitacora | LOGBOOK |
| Notificaciones | NestJS anuncios + triggers Oracle | /api/data/anuncios/notifications | NOTIFICATIONS |

## Permisos
ADMIN gestiona usuarios, departamentos, espacios, cobros, pagos manuales, anuncios y reservas. CONSERJE consulta departamentos, cobros, espacios, reservas, anuncios e incidencias y registra bitácora y actualiza tickets. RESIDENTE consulta solo su unidad, sus cobros, pagos, incidencias y reservas; consulta disponibilidad sin exponer otras unidades; crea incidencia y reserva propia y cancela reserva propia; consulta avisos/notificaciones y puede iniciar Webpay sandbox. F08 no se implementa sin aprobación de alcance. El usuario interno de Oracle no crea identidad B2C automáticamente. Eliminación de usuarios es lógica. La única exposición pública es Caddy, no endpoints de microservicios directamente. Para revisar individualmente, `docker compose logs <servicio>` y Gateway ADMIN.

## Relaciones principales
`APARTMENTS.RESIDENT_ID -> USUARIOS.ID` (una unidad por residente en este MVP). `GASTOS.DEPARTAMENTO_ID`, `RESERVAS.DEPARTAMENTO_ID`, `PAGOS.DEPARTAMENTO_ID`, `INCIDENTS.APARTMENT_ID`, `LOGBOOK.APARTMENT_ID` referencian APARTMENTS. `RESERVAS.ESPACIO_ID -> ESPACIOS.ID`, `PAGOS.GASTO_ID` y `WEBPAY_TX.GASTO_ID -> GASTOS.ID`. `NOTIFICATIONS.USER_ID` y `LOGBOOK.RECORDED_BY -> USUARIOS.ID`. Un cobro por departamento y período, un pago confirmado por cobro, bloqueo de reserva por deuda vencida y solapamiento en transacción. Notificaciones internas por aviso, cambio de estado y encomienda; no email/SMS/push externo.
