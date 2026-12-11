# Plan de gestión de riesgos — actualización experiencia 1
Fuente: Plan de Riesgos 02/11/2026. Mantiene evaluación cualitativa P×I: baja <0,05; media 0,05–0,14; alta ≥0,15, revisión semanal y antes de despliegue. Valores propuestos, no estadísticas.

| Riesgo | P | I | Prioridad | Respuesta | Responsable |
|---|---:|---:|---:|---|---|
| Crédito AWS Academy agotado / fin del lab | 0,5 | 0,8 | 0,40 alta | revisar saldo, detener recursos no usados, backup y entorno local | Scrum Master |
| Restricción Azure/B2C, expiración JWT o permisos | 0,3 | 0,8 | 0,24 alta | verificar URI, scope, roles, renovar sesión, no compartir tokens | QA/DBA |
| Oracle compartido: pérdida de volumen o migración fallida | 0,3 | 0,8 | 0,24 alta | respaldar BD detenida, migración aditiva, validar salud, rollback | QA/DBA |
| Contención de CPU/RAM y 40 GiB en 13 contenedores | 0,5 | 0,4 | 0,20 alta | build secuencial, docker stats, ampliar recursos si presupuesto | Backend |
| Fallo Webpay sandbox / credenciales ausentes | 0,5 | 0,4 | 0,20 alta | fail closed, revisión de transacciones, prueba oficial | Backend |
| Fuga de datos o accesos no autorizados | 0,3 | 0,8 | 0,24 alta | BFF RBAC, esquema compartido privado, backups y .env fuera de Git | QA/DBA |
| Certificado ACME o firewall | 0,3 | 0,4 | 0,12 media | comprobar 80/443, DNS y logs, no deshabilitar TLS | DevOps |
| Desacuerdo sobre F08 o alcance | 0,3 | 0,4 | 0,12 media | documentar diferido, aprobación PO/docente | PO |

Escalar riesgo alto en Daily/WhatsApp, registrar incidencia en GitHub/Trello y comunicar a docente si afecta hito. No eliminar datos ni activar fallas en producción.
