package cl.sige;
import java.nio.charset.StandardCharsets;
import java.util.*;
import javax.crypto.spec.SecretKeySpec;
import org.springframework.boot.*;
import org.springframework.boot.autoconfigure.*;
import org.springframework.context.annotation.*;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.security.config.annotation.web.builders.HttpSecurity;
import org.springframework.security.config.http.SessionCreationPolicy;
import org.springframework.security.oauth2.jwt.*;
import org.springframework.security.oauth2.core.*;
import org.springframework.security.oauth2.server.resource.authentication.JwtAuthenticationConverter;
import org.springframework.security.core.authority.SimpleGrantedAuthority;
import org.springframework.security.web.SecurityFilterChain;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.client.*;
import org.springframework.http.*;
import org.springframework.security.core.annotation.AuthenticationPrincipal;
@SpringBootApplication @RestController
public class Application {
 public static void main(String[] args){SpringApplication.run(Application.class,args);}
 @Value("${AUTH_URL}") String authUrl;
 @Bean JwtDecoder decoder(@Value("${JWT_SECRET}") String secret){
  if(secret.getBytes(StandardCharsets.UTF_8).length<32) throw new IllegalArgumentException("short secret");
  var d=NimbusJwtDecoder.withSecretKey(new SecretKeySpec(secret.getBytes(StandardCharsets.UTF_8),"HmacSHA256")).macAlgorithm(org.springframework.security.oauth2.jose.jws.MacAlgorithm.HS256).build();
  d.setJwtValidator(new DelegatingOAuth2TokenValidator<>(JwtValidators.createDefaultWithIssuer("sige-auth"),new JwtClaimValidator<List<String>>("aud",a->a!=null&&a.contains("sige-bff")))); return d;
 }
 @Bean SecurityFilterChain security(HttpSecurity h)throws Exception{
  var c=new JwtAuthenticationConverter(); c.setJwtGrantedAuthoritiesConverter(j->List.of(new SimpleGrantedAuthority("ROLE_"+j.getClaimAsString("role"))));
  // Exchange accepts an Entra token in the JSON body, not as a BFF bearer token.
  return h.csrf(x->x.disable()).sessionManagement(x->x.sessionCreationPolicy(SessionCreationPolicy.STATELESS)).authorizeHttpRequests(x->x.requestMatchers(HttpMethod.POST,"/api/auth/exchange").permitAll().requestMatchers("/api/health","/api/webpay/return").permitAll().requestMatchers("/api/gateway").hasRole("ADMIN").requestMatchers("/api/data/**","/api/me").hasAnyRole("ADMIN","RESIDENTE","CONSERJE").anyRequest().denyAll()).oauth2ResourceServer(x->x.jwt(y->y.jwtAuthenticationConverter(c))).build();
 }
 record Exchange(String accessToken){}
 @PostMapping("/api/auth/exchange") ResponseEntity<?> exchange(@RequestBody Exchange body){
  if(body.accessToken()==null || body.accessToken().isBlank()) return ResponseEntity.badRequest().build();
  try{var factory=new org.springframework.http.client.JdkClientHttpRequestFactory(java.net.http.HttpClient.newBuilder().connectTimeout(java.time.Duration.ofSeconds(5)).build()); factory.setReadTimeout(java.time.Duration.ofSeconds(20)); var upstream=RestClient.builder().requestFactory(factory).build().post().uri(authUrl+"/exchange").headers(h->h.setBearerAuth(body.accessToken())).retrieve().toEntity(Map.class);
   // Build a fresh HTTP response. Never propagate upstream transport/framing headers.
   return ResponseEntity.status(upstream.getStatusCode()).contentType(MediaType.APPLICATION_JSON).cacheControl(CacheControl.noStore()).body(upstream.getBody());}
  catch(HttpStatusCodeException e){return ResponseEntity.status(e.getStatusCode()).body(Map.of("error","Acceso rechazado o servicio no disponible"));}
  catch(RestClientException e){return ResponseEntity.status(503).body(Map.of("error","Auth no disponible"));}
 }
 @GetMapping("/api/health") Map<String,String> health(){return Map.of("status","UP");}
 @GetMapping("/api/me") Map<String,Object> me(@AuthenticationPrincipal Jwt j){return Map.of("id",j.getSubject(),"name",j.getClaimAsString("name"),"email",j.getClaimAsString("email"),"role",j.getClaimAsString("role"));}
 @GetMapping("/api/gateway") Map<String,Object> gateway(){return Map.of("gateway","UP","auth","configured","businessServices",9,"jwt","HS256");}
}
