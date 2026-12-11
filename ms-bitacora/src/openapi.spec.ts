import { Test } from '@nestjs/testing';
import request from 'supertest';
import { configureApp } from './configure-app.js';
import { LogbookController } from './logbook/logbook.controller.js';
import { LogbookService } from './logbook/logbook.service.js';
import { setupOpenApi } from './openapi.js';
import type { INestApplication } from '@nestjs/common';

describe('OpenAPI document', () => {
  let app: INestApplication;

  beforeEach(async () => {
    const moduleRef = await Test.createTestingModule({
      controllers: [LogbookController],
      providers: [
        {
          provide: LogbookService,
          useValue: { list: vi.fn(), get: vi.fn(), create: vi.fn(), update: vi.fn(), remove: vi.fn() },
        },
      ],
    }).compile();
    app = configureApp(moduleRef.createNestApplication());
    setupOpenApi(app);
    await app.init();
  });

  afterEach(async () => {
    await app.close();
  });

  it('serves the document as JSON', async () => {
    const response = await request(app.getHttpServer()).get('/api-json').expect(200);

    expect(response.body.openapi).toMatch(/^3\./);
    expect(response.body.info.title).toBe('SIGE Logbook API');
  });

  it('documents only its own resource', async () => {
    const { body } = await request(app.getHttpServer()).get('/api-json');

    expect(Object.keys(body.paths).sort()).toEqual(['/logbook', '/logbook/{id}']);
  });

  it('documents the five operations of the resource', async () => {
    const { body } = await request(app.getHttpServer()).get('/api-json');

    expect(Object.keys(body.paths['/logbook']).sort()).toEqual(['get', 'post']);
    expect(Object.keys(body.paths['/logbook/{id}']).sort()).toEqual(['delete', 'get', 'patch']);
  });

  it('converts the Zod body schema into an OpenAPI schema', async () => {
    const { body } = await request(app.getHttpServer()).get('/api-json');

    const schema = body.paths['/logbook'].post.requestBody.content['application/json'].schema;

    expect(Object.keys(schema.properties).sort()).toEqual(['apartmentId', 'details', 'recordedBy', 'type']);
    expect(schema.properties.type.enum).toEqual(['VISIT', 'PROVIDER', 'PARCEL']);
    expect(schema.required.sort()).toEqual(['apartmentId', 'details', 'recordedBy', 'type']);
  });

  it('documents the id path parameter', async () => {
    const { body } = await request(app.getHttpServer()).get('/api-json');

    const [parameter] = body.paths['/logbook/{id}'].get.parameters;

    expect(parameter.name).toBe('id');
    expect(parameter.in).toBe('path');
    expect(parameter.required).toBe(true);
  });

  it('serves the Swagger UI', async () => {
    await request(app.getHttpServer()).get('/api').expect(200);
  });
});
