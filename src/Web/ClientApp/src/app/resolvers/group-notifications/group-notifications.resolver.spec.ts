import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { groupNotificationsResolver } from './group-notifications.resolver';

describe('groupNotificationsResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => groupNotificationsResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
