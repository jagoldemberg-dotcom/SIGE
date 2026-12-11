import { DocumentBuilder, SwaggerModule } from '@nestjs/swagger';
import type { INestApplication } from '@nestjs/common';

export function setupOpenApi(app: INestApplication): INestApplication {
  const config = new DocumentBuilder()
    .setTitle('SIGE Announcements API')
    .setDescription('Official announcement board for the administration. Consumed by the SIGE BFF.')
    .setVersion('1.0')
    .addTag('announcements')
    .build();

  SwaggerModule.setup('api', app, () => SwaggerModule.createDocument(app, config));
  return app;
}
