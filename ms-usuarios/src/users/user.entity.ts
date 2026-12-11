import { Column, Entity, PrimaryGeneratedColumn } from 'typeorm';
import type { UserRole } from './users.schemas.js';

const toBoolean = {
  to: (value: boolean) => (value ? 1 : 0),
  from: (value: number) => Number(value) === 1,
};

@Entity('USUARIOS')
export class User {
  @PrimaryGeneratedColumn({ name: 'ID' })
  id!: number;

  @Column({ name: 'RUT', type: 'varchar2', length: 12, unique: true, nullable: true })
  rut!: string | null;

  @Column({ name: 'ENTRA_OID', type: 'varchar2', length: 36, unique: true })
  entraOid!: string;

  @Column({ name: 'NOMBRE', type: 'varchar2', length: 150 })
  name!: string;

  @Column({ name: 'CORREO', type: 'varchar2', length: 254, unique: true })
  email!: string;

  @Column({ name: 'ROL', type: 'varchar2', length: 20 })
  role!: UserRole;

  @Column({ name: 'ACTIVO', type: 'number', precision: 1, scale: 0, transformer: toBoolean })
  active!: boolean;
}
