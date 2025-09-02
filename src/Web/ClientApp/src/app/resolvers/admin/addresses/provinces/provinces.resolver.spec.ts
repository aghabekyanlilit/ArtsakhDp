import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { provincesResolver } from './provinces.resolver';

describe('provincesResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => provincesResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
