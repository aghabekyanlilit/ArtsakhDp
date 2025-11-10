import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { coOwnersListResolver } from './co-owners-list.resolver';

describe('coOwnersListResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => coOwnersListResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
