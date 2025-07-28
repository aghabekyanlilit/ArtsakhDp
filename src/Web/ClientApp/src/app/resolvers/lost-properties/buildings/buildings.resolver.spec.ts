import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { buildingsResolver } from './buildings.resolver';

describe('buildingsResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => buildingsResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
