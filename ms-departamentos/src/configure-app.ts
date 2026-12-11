import { StandardSchemaValidationPipe, Catch, HttpException, type ExceptionFilter, type ArgumentsHost } from '@nestjs/common';
import type { INestApplication } from '@nestjs/common';

@Catch()
class DbFilter implements ExceptionFilter {
  catch(error: unknown, host: ArgumentsHost) {
    const res = host.switchToHttp().getResponse();
    if (error instanceof HttpException) { res.status(error.getStatus()).json(error.getResponse()); return; }
    const msg = String(error);
    if (/ORA-00001|ORA-02291|ORA-02292|ORA-20002/.test(msg)) { res.status(409).json({message:'Conflicto de datos o referencia inexistente'}); return; }
    res.status(500).json({message:'Error interno del servicio'});
  }
}
export function configureApp(app: INestApplication): INestApplication {
  app.useGlobalFilters(new DbFilter());
  app.useGlobalPipes(new StandardSchemaValidationPipe());
  return app;
}
