import { DataSource } from 'typeorm';
import { Body, Controller, Delete, Get, HttpCode, Param, Patch, Post } from '@nestjs/common';
import { AnnouncementsService } from './announcements.service.js';
import {
  createAnnouncementSchema,
  idSchema,
  updateAnnouncementSchema,
  type CreateAnnouncement,
  type UpdateAnnouncement,
} from './announcements.schemas.js';

@Controller('announcements')
export class AnnouncementsController {
  constructor(private readonly announcements: AnnouncementsService, private readonly db: DataSource) {}

  @Get()
  list() {
    return this.announcements.list();
  }

  @Get('notifications/:userId')
  async notifications(@Param('userId', { schema: idSchema }) userId: number) {
    const rows = await this.db.query('SELECT ID, USER_ID, TITLE, BODY, CREATED_AT FROM NOTIFICATIONS WHERE USER_ID=:1 ORDER BY ID DESC FETCH FIRST 500 ROWS ONLY',[userId]);
    return rows.map((x: any) => ({id:x.ID,userId:x.USER_ID,title:x.TITLE,body:x.BODY,createdAt:x.CREATED_AT}));
  }

  @Get(':id')
  get(@Param('id', { schema: idSchema }) id: number) {
    return this.announcements.get(id);
  }

  @Post()
  create(@Body({ schema: createAnnouncementSchema }) data: CreateAnnouncement) {
    return this.announcements.create(data);
  }

  @Patch(':id')
  update(
    @Param('id', { schema: idSchema }) id: number,
    @Body({ schema: updateAnnouncementSchema }) changes: UpdateAnnouncement,
  ) {
    return this.announcements.update(id, changes);
  }

  @Delete(':id')
  @HttpCode(204)
  remove(@Param('id', { schema: idSchema }) id: number) {
    return this.announcements.remove(id);
  }
}
