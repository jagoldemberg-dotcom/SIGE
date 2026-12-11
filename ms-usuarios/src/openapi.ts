import { DocumentBuilder, SwaggerModule } from '@nestjs/swagger';
import type { INestApplication } from '@nestjs/common';

export function setupOpenApi(app: INestApplication): INestApplication {
  const config = new DocumentBuilder()
    .setTitle('SIGE Users API')
    .setDescription('Resident, concierge and administrator profiles. Consumed by the SIGE BFF.')
    .setVersion('1.0')
    .addTag('users')
    .build();

  SwaggerModule.setup('api', app, () => SwaggerModule.createDocument(app, config));
  return app;
}
