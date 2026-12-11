import { NestFactory } from '@nestjs/core';
import { AppModule } from './app.module.js';
import { configureApp } from './configure-app.js';
import { setupOpenApi } from './openapi.js';

async function bootstrap() {
  const app = await NestFactory.create(AppModule);
  configureApp(app);
  const server = app.getHttpAdapter();
  server.get('/health', (_req: any, res: any) => server.reply(res, { status: 'UP' }, 200));

  if (process.env.NODE_ENV !== 'production') {
    setupOpenApi(app);
  }

  await app.listen(process.env.PORT ?? 3002);
}

await bootstrap();
