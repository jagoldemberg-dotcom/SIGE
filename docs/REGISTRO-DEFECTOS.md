# Registro de defectos y correcciones

## Defectos observados por revisión estática de ms-sige.zip (no equivalen a pruebas ejecutadas)
| ID | Hallazgo | Gravedad / impacto | Corrección implementada | Validación pendiente |
|---|---|---|---|---|
| D01 | .NET registraba repositorios singleton InMemory con seeds y morosidad fija | Alta / pérdida de registros, deudas incorrectas | ODP.NET y consultas Oracle, tablas y transacciones | CP01, F04-05, reinicio |
| D02 | Nest usuarios usaba USERS, rol RESIDENT/CONCIERGE; auth consultaba USUARIOS con RESIDENTE/CONSERJE | Alta / permisos inconsistentes | Misma tabla y roles, Object ID único, desactivación lógica | F01 y SEC |
| D03 | Reserva validaba solapamiento antes de insertar, sin serialización; no aforo/horario | Alta / sobreventa y capacidad | Bloqueo de fila ESPACIOS + consulta transaccional, aforo/horario | CP02, F02-01/02/09 |
| D04 | Pago simulaba estado y no actualizaba cobro ni verificaba monto contra BD | Alta / saldo incorrecto | Valida cobro, monto y estado; transacción actualiza saldo; Webpay sandbox separado | F04, prueba Webpay |
| D05 | Gastos prorrateados por inserciones independientes, sin conservación de CLP entero | Alta / total no cuadra | Lote transaccional, suma 100 exacta, diferencia asignada al último departamento | QA-D03, F03 |
| D06 | Frontend v1 manejaba datos locales y BFF sin rutas de negocio | Alta / operaciones no persistentes | Angular API y BFF con allow-list, autenticación y filtros por rol/unidad | suite y M01-M09 |
| D07 | Bitácora no contemplaba proveedor, no notificaciones persistentes | Media / seguimiento incompleto | PROVIDER y triggers de notificaciones | F06/07 |
| D08 | Se devolvían encabezados de transporte duplicados en BFF v1 (502 previo, ya corregido y confirmado por usuario) | Alta / login bloqueado | Respuesta HTTP nueva; conservar parche | regresión AUTH |
| D09 | Dockerfile .NET seleccionaba proyecto implícito, fallaba al incluir metadata Mac (MSB1011 previo) | Alta / despliegue bloqueado | Publicación explícita y .dockerignore | compilación EC2 |

## Defectos sembrados en versión QA (reproducción controlada)
| ID / caso | Condición | Esperado | Antes previsto, no medido | Corrección | Gravedad e impacto |
|---|---|---|---|---|---|
| QA-D01 | POST espacio con aforo=0 | 400 | 409 de Oracle, validación tardía | Restituir validación >0 en EspacioComunService | Media: mensaje/contrato incorrecto, DB evita persistencia |
| QA-D02 | POST gasto período BAD | 400 | 201 con período no válido | Expresión YYYY-MM en GastoComunService | Alta: cobro con período no interpretable |
| QA-D03 | 101 CLP repartidos 50/50 | 101 | 100 por redondeo independiente | Conservar pesos enteros y saldo residual | Alta: descuadre financiero |

Implementación: compose QA pasa `QA_DEFECTS=true` a los servicios afectados y migrador; final lo fija a false. `Db.Qa` elige únicamente las ramas anteriores. No se inyectan fallas de autenticación ni se cambia autorización. Índices de rendimiento se aplican en final; si se desea repetir el antes, usar nueva base QA o ejecutar 05-quitar-indices-qa.sql SOLO en ella. Los resultados de los casos se obtienen con `qa/test_api.py`, no se rellenan retrospectivamente. Estado de correcciones: código preparado; regresión pendiente de ejecución. F04 Webpay requiere prueba real sandbox y F08 requiere decisión.
