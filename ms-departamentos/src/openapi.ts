import { DocumentBuilder, SwaggerModule } from '@nestjs/swagger';
import type { INestApplication } from '@nestjs/common';

export function setupOpenApi(app: INestApplication): INestApplication {
  const config = new DocumentBuilder()
    .setTitle('SIGE Apartments API')
    .setDescription('Apartment units and the residents assigned to them. Consumed by the SIGE BFF.')
    .setVersion('1.0')
    .addTag('apartments')
    .build();

  SwaggerModule.setup('api', app, () => SwaggerModule.createDocument(app, config));
  return app;
}
