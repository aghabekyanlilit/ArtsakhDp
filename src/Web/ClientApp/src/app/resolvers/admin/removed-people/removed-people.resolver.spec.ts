import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { removedPeopleResolver } from './removed-people.resolver';

describe('removedPeopleResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => removedPeopleResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
