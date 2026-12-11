import { DocumentBuilder, SwaggerModule } from '@nestjs/swagger';
import type { INestApplication } from '@nestjs/common';

export function setupOpenApi(app: INestApplication): INestApplication {
  const config = new DocumentBuilder()
    .setTitle('SIGE Incidents API')
    .setDescription('Incident tickets raised for the building. Consumed by the SIGE BFF.')
    .setVersion('1.0')
    .addTag('incidents')
    .build();

  SwaggerModule.setup('api', app, () => SwaggerModule.createDocument(app, config));
  return app;
}
