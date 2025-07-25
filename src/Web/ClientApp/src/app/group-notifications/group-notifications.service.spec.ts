import { TestBed } from '@angular/core/testing';

import { GroupNotificationsService } from './group-notifications.service';

describe('GroupNotificationsService', () => {
  let service: GroupNotificationsService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(GroupNotificationsService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
