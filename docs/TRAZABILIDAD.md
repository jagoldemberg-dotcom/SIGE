# Trazabilidad requerimientos / evaluación Semana 8

| Requisito | Código / alcance | Pruebas previstas | Estado |
|---|---|---|---|
| F01 | CRUD/activación ms-usuarios, identidad B2C, rol Oracle; administración no crea cuenta B2C | AUTH, SEC, F01-01..04 | Implementación, prueba integrada pendiente |
| F02 | espacios/horario, reservas, aforo, mora, solapamiento, disponibilidad | CP01/02, F02-01..09 | Implementación, pendiente |
| F03 | prorrateo CLP, cobros únicos por mes, historial | QA-D02/D03, F03-01/02 | Implementación, pendiente |
| F04 | pagos manuales persistentes + Webpay Plus integración REST | F04-01..06, F04-WEB manual | Parcial: requiere credenciales y prueba sandbox; producción no incluida |
| F05 | tickets propios y actualización de estados, seguimiento | F05-01..03 | Implementación, pendiente |
| F06 | avisos y notificación interna automática | F06-01..04 | Implementación, pendiente; canales externos no implementados |
| F07 | visita, proveedor, encomienda y aviso al residente | F07-01..03, VISIT/PROVIDER/PARCEL | Implementación, pendiente |
| F08 | votaciones/asambleas, no definido en MVP original | N/A | Fuera de alcance hasta aprobación docente/PO |

## Pauta (100 puntos)
| Criterio | Puntaje máximo | Evidencia requerida |
|---|---:|---|
| Pruebas funcionalidad, defectos, rendimiento | 16 | qa/results/antes.json, despues.json, perf-*.json, capturas manuales |
| Gravedad e impacto | 17 | REGISTRO-DEFECTOS.md, agregar fallas reales de ejecución |
| Correcciones | 16 | Diff antes/después, resultados regresión, commits |
| Optimización: tiempo, recursos y eficiencia | 17 | media/p95, CPU/RAM, req/s, error %, EXPLAIN PLAN |
| Nuevas funcionalidades, despliegue y accesibilidad nube | 17 | ARQUITECTURA.md, URL, Gateway, docker compose ps, capturas |
| Documentos experiencia 1 actualizados en repositorio | 17 | docs/actualizados y originales de referencia; publicar todo con permiso docente |

No se asigna puntaje hasta que el docente evalúe evidencia real. Pauta pp. 3–6, formato de respuesta pp. 2–4. Los seis criterios suman 100 puntos.
