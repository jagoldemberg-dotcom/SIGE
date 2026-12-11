import { z } from 'zod';

export const userRoleSchema = z.enum(['ADMIN', 'CONSERJE', 'RESIDENTE']);

export const idSchema = z.coerce.number().int().positive();

export const createUserSchema = z.strictObject({
  rut: z.string().trim().min(8).max(12).nullable().optional(),
  entraOid: z.uuid(),
  name: z.string().trim().min(1).max(150),
  email: z.email().max(254),
  role: userRoleSchema,
});

export const updateUserSchema = createUserSchema.omit({ entraOid: true })
  .partial()
  .extend({ active: z.boolean().optional() });

export type UserRole = z.infer<typeof userRoleSchema>;
export type CreateUser = z.infer<typeof createUserSchema>;
export type UpdateUser = z.infer<typeof updateUserSchema>;
