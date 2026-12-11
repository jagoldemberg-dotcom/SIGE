import { Test } from '@nestjs/testing';
import request from 'supertest';
import { configureApp } from './configure-app.js';
import { IncidentsController } from './incidents/incidents.controller.js';
import { IncidentsService } from './incidents/incidents.service.js';
import { setupOpenApi } from './openapi.js';
import type { INestApplication } from '@nestjs/common';

describe('OpenAPI document', () => {
  let app: INestApplication;

  beforeEach(async () => {
    const moduleRef = await Test.createTestingModule({
      controllers: [IncidentsController],
      providers: [
        {
          provide: IncidentsService,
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
    expect(response.body.info.title).toBe('SIGE Incidents API');
  });

  it('documents only its own resource', async () => {
    const { body } = await request(app.getHttpServer()).get('/api-json');

    expect(Object.keys(body.paths).sort()).toEqual(['/incidents', '/incidents/scope/{id}', '/incidents/{id}']);
  });

  it('documents the five operations of the resource', async () => {
    const { body } = await request(app.getHttpServer()).get('/api-json');

    expect(Object.keys(body.paths['/incidents']).sort()).toEqual(['get', 'post']);
    expect(Object.keys(body.paths['/incidents/{id}']).sort()).toEqual(['delete', 'get', 'patch']);
  });

  it('converts the Zod body schema into an OpenAPI schema', async () => {
    const { body } = await request(app.getHttpServer()).get('/api-json');

    const schema = body.paths['/incidents'].post.requestBody.content['application/json'].schema;

    expect(Object.keys(schema.properties).sort()).toEqual(['apartmentId', 'description', 'title']);
    expect(schema.required.sort()).toEqual(['apartmentId', 'description', 'title']);
  });

  it('documents the id path parameter', async () => {
    const { body } = await request(app.getHttpServer()).get('/api-json');

    const [parameter] = body.paths['/incidents/{id}'].get.parameters;

    expect(parameter.name).toBe('id');
    expect(parameter.in).toBe('path');
    expect(parameter.required).toBe(true);
  });

  it('serves the Swagger UI', async () => {
    await request(app.getHttpServer()).get('/api').expect(200);
  });
});
