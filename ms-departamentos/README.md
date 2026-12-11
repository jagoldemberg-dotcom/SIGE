# ms-departamentos

Apartment units and the residents assigned to them — a NestJS microservice of the SIGE system. Owns the `APARTMENTS` table and exposes
the `/apartments` resource. Consumed by the SIGE BFF (Spring Boot), never by the frontend
directly.

Covers EDT task 11 (Desarrollo CRUD Departamentos).

## Configuration

Create a `.env` in this folder, or set the same variables in the environment:

| Variable | Example | What it is |
| --- | --- | --- |
| `DB_CONNECT_STRING` | `localhost:1521/FREEPDB1` | Oracle easy-connect string |
| `DB_USER` | `sige` | Schema user |
| `DB_PASSWORD` | `sige` | Schema password |
| `DB_SYNC` | `true` | Let TypeORM align the table to the entity |
| `PORT` | `3002` | Defaults to `3002` |

The Oracle instance is shared with the other SIGE operations microservices and is
provisioned outside this repository.

**`DB_SYNC` must be `false` against the shared schema.** `synchronize` only touches the
`APARTMENTS` table, so the other services' tables are safe. The danger is inside this one:
it drops any column that exists in `APARTMENTS` but is not declared in the entity. If the DBA
adds a column here, `DB_SYNC=true` deletes it on the next boot. Use `true` only against a
throwaway local database.

## Run it

```bash
npm install
npm run start:dev
```

| URL | What it is |
| --- | --- |
| `http://localhost:3002/apartments` | The resource |
| `http://localhost:3002/api` | Swagger UI |
| `http://localhost:3002/api-json` | OpenAPI 3 document, for client generation |

`setupOpenApi` is skipped when `NODE_ENV=production`: Swagger serves its three routes to
anyone who can reach the process, and guards do not run on them.

## Docker

```bash
docker build -t ms-departamentos .
docker run --env-file .env -p 3002:3002 ms-departamentos
```

The image sets `NODE_ENV=production`, so Swagger is off inside it. To hand the contract
to the BFF from a container, override it: `-e NODE_ENV=development`.

## Tests

```bash
npm test          # unit tests
npm run test:cov  # with coverage, 70% threshold on all four metrics
```

Repositories, entities, modules and `main.ts` are excluded from coverage: they are
TypeORM delegations, decorator declarations and wiring. Inflating the number by mocking
the ORM was rejected. What stays measured is the controller, the service and the Zod
schemas, which is where the decisions live.

## Warning

This service validates no token. It must stay on a private network behind the BFF.
