import { DocumentBuilder, SwaggerModule } from '@nestjs/swagger';
import type { INestApplication } from '@nestjs/common';

export function setupOpenApi(app: INestApplication): INestApplication {
  const config = new DocumentBuilder()
    .setTitle('SIGE Logbook API')
    .setDescription('Concierge logbook of visits and parcels. Consumed by the SIGE BFF.')
    .setVersion('1.0')
    .addTag('logbook')
    .build();

  SwaggerModule.setup('api', app, () => SwaggerModule.createDocument(app, config));
  return app;
}
