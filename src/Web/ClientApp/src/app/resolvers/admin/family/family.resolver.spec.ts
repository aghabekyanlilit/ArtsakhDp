import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { familyResolver } from './family.resolver';

describe('familyResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => familyResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
