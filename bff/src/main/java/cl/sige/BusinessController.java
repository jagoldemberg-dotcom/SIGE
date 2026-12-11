package cl.sige;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ObjectNode;
import jakarta.servlet.http.HttpServletRequest;
import java.net.URI;
import java.time.Duration;
import java.util.*;
import org.springframework.http.*;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.client.*;
import org.springframework.security.oauth2.jwt.Jwt;
import org.springframework.security.core.annotation.AuthenticationPrincipal;
import org.springframework.web.server.ResponseStatusException;
import org.springframework.web.util.UriComponentsBuilder;

@RestController
public class BusinessController {
 record Service(String host,String path,boolean nest){}
 private static final Map<String,Service> ROUTES=Map.of(
  "usuarios",new Service("ms-usuarios:3001","/users",true),
  "departamentos",new Service("ms-departamentos:3001","/apartments",true),
  "anuncios",new Service("ms-anuncios:3001","/announcements",true),
  "incidencias",new Service("ms-incidencias:3001","/incidents",true),
  "bitacora",new Service("ms-bitacora:3001","/logbook",true),
  "espacios-comunes",new Service("ms-espacios-comunes:8080","/api/espacioscomunes",false),
  "gastos-comunes",new Service("ms-gastos-comunes:8080","/api/gastoscomunes",false),
  "pagos",new Service("ms-pagos:8080","/api/pagos",false),
  "reservas",new Service("ms-reservas:8080","/api/reservas",false));
 private final RestClient client;
 private final ObjectMapper mapper;
 public BusinessController(ObjectMapper mapper){this.mapper=mapper;var factory=new org.springframework.http.client.JdkClientHttpRequestFactory(java.net.http.HttpClient.newBuilder().connectTimeout(Duration.ofSeconds(4)).build());factory.setReadTimeout(Duration.ofSeconds(50));client=RestClient.builder().requestFactory(factory).build();}
 private ResponseEntity<JsonNode> call(Service s,String path,HttpMethod method,JsonNode body){
   var request=client.method(method).uri(URI.create("http://"+s.host()+path));
   if(body!=null)request.contentType(MediaType.APPLICATION_JSON).body(body);
   var upstream=request.retrieve().toEntity(JsonNode.class);
   return ResponseEntity.status(upstream.getStatusCode()).contentType(MediaType.APPLICATION_JSON).cacheControl(CacheControl.noStore()).body(upstream.getBody());
 }
 private JsonNode get(String m,String suffix){var s=ROUTES.get(m);return call(s,s.path()+suffix,HttpMethod.GET,null).getBody();}
 private static void deny(){throw new ResponseStatusException(HttpStatus.FORBIDDEN,"Acceso no autorizado");}
 private static void bad(String msg){throw new ResponseStatusException(HttpStatus.BAD_REQUEST,msg);}
 private static int id(JsonNode n){if(n==null||!n.isIntegralNumber()||!n.canConvertToInt()||n.intValue()<=0)bad("ID inválido");return n.intValue();}
 private int ownApartment(int uid){var rows=get("departamentos","/scope/"+uid);if(rows==null||!rows.isArray()||rows.size()!=1)deny();return id(rows.get(0).get("id"));}
 private String currentRole(Jwt jwt,int uid){var user=get("usuarios","/"+uid);if(user==null||!user.path("active").asBoolean()||!user.path("role").asText().equals(jwt.getClaimAsString("role")))deny();return user.path("role").asText();}
 @RequestMapping(path={"/api/data/{module}","/api/data/{module}/**"},method={RequestMethod.GET,RequestMethod.POST,RequestMethod.PUT,RequestMethod.PATCH,RequestMethod.DELETE})
 public ResponseEntity<JsonNode> data(@PathVariable String module,HttpServletRequest req,@RequestBody(required=false) JsonNode payload,@AuthenticationPrincipal Jwt jwt){
   int uid=Integer.parseInt(jwt.getSubject());String role=currentRole(jwt,uid);boolean admin=role.equals("ADMIN"),resident=role.equals("RESIDENTE"),staff=admin||role.equals("CONSERJE");
   var service=ROUTES.get(module);if(service==null)throw new ResponseStatusException(HttpStatus.NOT_FOUND);
   String suffix=req.getRequestURI().substring(("/api/data/"+module).length());HttpMethod method=HttpMethod.valueOf(req.getMethod());boolean read=method==HttpMethod.GET;
   if(payload!=null&&!payload.isObject())bad("Se requiere objeto JSON");ObjectNode body=payload==null?mapper.createObjectNode():(ObjectNode)payload;
   // Exact allow-list; never forward an arbitrary destination or path.
   boolean collection=suffix.isEmpty(),single=suffix.matches("/[1-9][0-9]{0,8}"),state=suffix.matches("/[1-9][0-9]{0,8}/estado");
   if(req.getQueryString()!=null && !(module.equals("reservas")&&suffix.equals("/disponibilidad")&&read))bad("Consulta no permitida");
   if(module.equals("usuarios")){
    if(!admin)deny();if(!(collection&&(read||method==HttpMethod.POST)||single&&(read||method==HttpMethod.PATCH||method==HttpMethod.DELETE)))bad("Operación no permitida");
    if(single&&!read&&suffix.equals("/"+uid)&&(method==HttpMethod.DELETE||body.has("role")||body.has("active")))deny();
   } else if(module.equals("departamentos")){
    if(!staff&&!resident)deny();if(resident){if(!read||!collection)deny();suffix="/scope/"+uid;}
    else if(!(collection&&(read||admin&&method==HttpMethod.POST)||single&&(read||admin&&(method==HttpMethod.PATCH||method==HttpMethod.DELETE))))deny();
   } else if(module.equals("anuncios")){
    if(read&&suffix.equals("/notifications"))suffix="/notifications/"+uid;
    else if(!(collection&&(read||admin&&method==HttpMethod.POST)||single&&(read||admin&&(method==HttpMethod.PATCH||method==HttpMethod.DELETE))))deny();
   } else if(module.equals("bitacora")){
    if(!staff)deny();if(!(collection&&(read||method==HttpMethod.POST)||single&&(read||method==HttpMethod.PATCH||admin&&method==HttpMethod.DELETE)))deny();
    if(!read&&method!=HttpMethod.DELETE)body.put("recordedBy",uid);
   } else if(module.equals("incidencias")){
    if(resident){int apt=ownApartment(uid);if(read&&collection)suffix="/scope/"+apt;else if(method==HttpMethod.POST&&collection){if(body.has("apartmentId")&&id(body.get("apartmentId"))!=apt)deny();body.put("apartmentId",apt);}else deny();}
    else if(!(collection&&(read||method==HttpMethod.POST)||single&&(read||method==HttpMethod.PATCH||admin&&method==HttpMethod.DELETE)))deny();
   } else if(module.equals("espacios-comunes")){
    if(!(collection&&(read||admin&&method==HttpMethod.POST)||single&&(read||admin&&(method==HttpMethod.PUT||method==HttpMethod.DELETE))))deny();
   } else if(module.equals("gastos-comunes")){
    if(resident){if(!read||!collection)deny();suffix="/departamento/"+ownApartment(uid);}
    else if(!(collection&&(read||admin&&method==HttpMethod.POST)||single&&(read||admin&&(method==HttpMethod.PUT||method==HttpMethod.DELETE))||admin&&method==HttpMethod.POST&&suffix.equals("/prorrateo")))deny();
   } else if(module.equals("pagos")){
    if(!admin&&!resident)deny();
    if(read&&collection&&resident)suffix="/departamento/"+ownApartment(uid);
    else if(method==HttpMethod.POST&&(suffix.equals("/webpay/start")||suffix.equals("/webpay/commit"))){if(resident){int apt=ownApartment(uid);if(body.has("departamentoId")&&id(body.get("departamentoId"))!=apt)deny();body.put("departamentoId",apt);}}
    else if(!(read&&(collection||admin&&single)||admin&&method==HttpMethod.POST&&collection))deny();
   } else if(module.equals("reservas")){
    if(read&&suffix.equals("/disponibilidad")){
      var uri=UriComponentsBuilder.fromPath(service.path()+suffix);
      for(String key:List.of("espacioComunId","fechaInicio","fechaFin","asistentes")){String val=req.getParameter(key);if(val==null||val.length()>40||!val.matches("[0-9TtZz:+.\\-]+"))bad("Parámetros de disponibilidad inválidos");uri.queryParam(key,val);}
      return call(service,uri.build().encode().toUriString(),HttpMethod.GET,null);
    }
    if(resident){int apt=ownApartment(uid);if(read&&collection)suffix="/departamento/"+apt;else if(method==HttpMethod.POST&&collection){if(body.has("departamentoId")&&id(body.get("departamentoId"))!=apt)deny();body.put("departamentoId",apt);}else if(method==HttpMethod.PATCH&&state){var item=get("reservas",suffix.substring(0,suffix.length()-7));if(item==null||item.path("departamentoId").asInt()!=apt)deny();if(!body.path("estado").asText().equals("Cancelada"))deny();}else deny();}
    else if(!(collection&&(read||admin&&method==HttpMethod.POST)||single&&(read||admin&&method==HttpMethod.DELETE)||admin&&state&&method==HttpMethod.PATCH))deny();
   }
   return call(service,service.path()+suffix,method,read||method==HttpMethod.DELETE?null:body);
 }
 @RequestMapping(path="/api/webpay/return",method={RequestMethod.GET,RequestMethod.POST})
 public ResponseEntity<Void> paymentReturn(HttpServletRequest req){
   var uri=UriComponentsBuilder.fromPath("/");
   for(String k:List.of("token_ws","TBK_TOKEN","TBK_ORDEN_COMPRA")){String v=req.getParameter(k);if(v!=null&&v.length()<=200&&v.matches("[a-zA-Z0-9_-]+"))uri.queryParam(k,v);}
   return ResponseEntity.status(HttpStatus.SEE_OTHER).location(uri.build().encode().toUri()).cacheControl(CacheControl.noStore()).build();
 }
 @GetMapping("/api/data/health-services") public ResponseEntity<?> healthServices(@AuthenticationPrincipal Jwt jwt){if(!currentRole(jwt,Integer.parseInt(jwt.getSubject())).equals("ADMIN"))deny();var result=new TreeMap<String,String>();ROUTES.forEach((key,s)->{try{call(s,"/health",HttpMethod.GET,null);result.put(key,"UP");}catch(Exception e){result.put(key,"DOWN");}});return ResponseEntity.ok(result);}
 @ExceptionHandler(ResponseStatusException.class) ResponseEntity<?> rejected(ResponseStatusException e){return ResponseEntity.status(e.getStatusCode()).body(Map.of("error",e.getReason()==null?"Solicitud rechazada":e.getReason()));}
 @ExceptionHandler(HttpStatusCodeException.class) ResponseEntity<?> upstream(HttpStatusCodeException e){if(e.getStatusCode().is5xxServerError())return ResponseEntity.status(e.getStatusCode()).body(Map.of("error","Error del servicio"));try{return ResponseEntity.status(e.getStatusCode()).body(mapper.readTree(e.getResponseBodyAsString()));}catch(Exception ignored){return ResponseEntity.status(e.getStatusCode()).body(Map.of("error","Solicitud rechazada"));}}
 @ExceptionHandler(RestClientException.class) ResponseEntity<?> unavailable(RestClientException e){return ResponseEntity.status(503).body(Map.of("error","Microservicio no disponible"));}
}
