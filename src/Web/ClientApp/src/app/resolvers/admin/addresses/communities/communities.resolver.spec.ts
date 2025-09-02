import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { communitiesResolver } from './communities.resolver';

describe('communitiesResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => communitiesResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
