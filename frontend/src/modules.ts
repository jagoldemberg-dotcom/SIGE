export type Role='ADMIN'|'RESIDENTE'|'CONSERJE';
export type Row=Record<string,any>;
export interface Field {key:string;label:string;type?:string;options?:string[];readonly?:boolean;optional?:boolean;ref?:string}
export interface Module {key:string;title:string;description:string;fields:Field[];roles:Role[];write:Role[];rows:Row[];method?:string}
const admin:Role[]=['ADMIN'], all:Role[]=['ADMIN','RESIDENTE','CONSERJE'], staff:Role[]=['ADMIN','CONSERJE'];
const f=(key:string,label:string,type='text',options?:string[],readonly=false,optional=false,ref?:string):Field=>({key,label,type,options,readonly,optional,ref});
const ro=(key:string,label:string,type='text')=>f(key,label,type,undefined,true);
const ref=(key:string,label:string,source:string,optional=false)=>f(key,label,'number',undefined,false,optional,source);
const mod=(key:string,title:string,description:string,fields:Field[],roles:Role[],write:Role[],method='PATCH'):Module=>({key,title,description,fields,roles,write,rows:[],method});
export const MODULES:Module[]=[
 mod('usuarios','Usuarios','Identidades B2C y permisos de Oracle',[f('entraOid','Object ID B2C'),f('rut','RUT','text',undefined,false,true),f('name','Nombre'),f('email','Correo','email'),f('role','Rol','select',['ADMIN','RESIDENTE','CONSERJE']),f('active','Activo','boolean')],admin,admin),
 mod('departamentos','Departamentos','Unidades y residentes vinculados',[f('number','Unidad'),f('floor','Piso','number'),ref('residentId','ID residente','usuarios',true)],all,admin),
 mod('gastos-comunes','Gastos comunes','Cobros mensuales, historial y prorrateo CLP',[ref('departamentoId','Departamento','departamentos'),f('periodo','Período','month'),f('porcentajeProrrateo','Porcentaje','number'),f('montoAsignado','Monto CLP','number'),f('fechaVencimiento','Vencimiento','datetime-local'),f('estado','Estado','select',['Pendiente','Moroso'])],all,admin,'PUT'),
 mod('pagos','Pagos','Registro histórico y Webpay de integración',[ref('gastoComunId','ID cobro','gastos-comunes'),ref('departamentoId','Departamento','departamentos'),f('monto','Monto CLP','number'),f('metodoPago','Método','select',['Transferencia','Efectivo']),f('numeroComprobante','Comprobante'),ro('fechaPago','Fecha','date'),ro('estado','Estado')],['ADMIN','RESIDENTE'],admin),
 mod('espacios-comunes','Espacios comunes','Capacidad y horario de uso en Chile',[f('nombre','Espacio'),f('descripcion','Descripción','text',undefined,false,true),f('aforoMaximo','Aforo','number'),f('costoReserva','Costo reserva CLP','number'),f('horaInicio','Hora apertura (0–23)','number'),f('horaFin','Hora cierre (1–24)','number'),f('activo','Activo','boolean')],all,admin,'PUT'),
 mod('reservas','Reservas','Agendamiento con disponibilidad, aforo y morosidad',[ref('espacioComunId','Espacio','espacios-comunes'),ref('departamentoId','Departamento','departamentos'),f('fechaInicio','Inicio','datetime-local'),f('fechaFin','Término','datetime-local'),f('asistentes','Asistentes','number'),ro('estado','Estado')],all,['ADMIN','RESIDENTE']),
 mod('anuncios','Mural oficial','Comunicaciones de administración',[f('title','Título'),f('body','Contenido'),ro('publishedAt','Publicado','date')],all,admin),
 mod('incidencias','Incidencias','Tickets y seguimiento',[f('title','Título'),f('description','Descripción'),ref('apartmentId','Departamento','departamentos'),f('status','Estado','select',['OPEN','IN_PROGRESS','CLOSED']),ro('createdAt','Creado','date')],all,all),
 mod('bitacora','Bitácora','Visitas, proveedores y encomiendas',[f('type','Tipo','select',['VISIT','PROVIDER','PARCEL']),f('details','Detalle'),ref('apartmentId','Departamento','departamentos'),ro('recordedBy','Registrado por'),ro('recordedAt','Fecha','date')],staff,staff),
 mod('notificaciones','Notificaciones','Avisos automáticos persistentes de tu cuenta',[ro('title','Título'),ro('body','Contenido'),ro('createdAt','Fecha','date')],all,[])
];
