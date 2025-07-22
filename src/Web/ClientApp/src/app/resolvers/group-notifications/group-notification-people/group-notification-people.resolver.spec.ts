import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { groupNotificationPeopleResolver } from './group-notification-people.resolver';

describe('groupNotificationPeopleResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => groupNotificationPeopleResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
