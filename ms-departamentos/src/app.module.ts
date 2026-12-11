import { existsSync } from 'node:fs';
import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { ApartmentsModule } from './apartments/apartments.module.js';

if (existsSync('.env')) {
  process.loadEnvFile('.env');
}

@Module({
  imports: [
    TypeOrmModule.forRoot({
      type: 'oracle',
      connectString: process.env.DB_CONNECT_STRING,
      username: process.env.DB_USER,
      password: process.env.DB_PASSWORD,
      autoLoadEntities: true,
      synchronize: false,
    }),
    ApartmentsModule,
  ],
})
export class AppModule {}
