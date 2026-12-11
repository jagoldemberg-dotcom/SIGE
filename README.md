# SIGE v2 — Sistema Integral de Gestión de Edificios
Grupo 9 · Taller Aplicado de Software · Semana 8.

Integración de SIGE v1 corregido y los nueve microservicios aportados. Una instancia Oracle FREEPDB1 compartida, Angular sin seeds de negocio, BFF Spring Boot, Microsoft Azure AD B2C, ms-auth .NET 8, cinco NestJS y cuatro .NET 8. Notificaciones en BD; pagos manuales y Webpay sandbox configurable. No ejecutar este código como producción real sin pruebas de seguridad y aprobación. No incluye F08 ni credenciales reales.

- [Despliegue EC2 y migración](docs/GUIA-DESPLIEGUE.md)
- [QA antes/después y evidencias](docs/GUIA-QA.md)
- [Arquitectura y API](docs/ARQUITECTURA.md)
- [Registro de defectos](docs/REGISTRO-DEFECTOS.md)
- [Trazabilidad y pauta](docs/TRAZABILIDAD.md)
- [Actualización experiencia 1](docs/actualizados/)

**Validación:** análisis de fuentes, TypeScript sintáctico, YAML, shell y Python; compilación completa y pruebas contra Oracle/B2C pendientes. Los ZIP no incluyen `.env`, llaves ni datos de volumen. Antes de desplegar sobre v1 respaldar código y BD. Solo frontend expuesto. Los tests unitarios contienen mocks (solo tests), ningún repositorio runtime de negocio usa memoria. La tabla usuarios conserva identidades y roles previos. El frontend requiere autenticación real.
