import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { legalEntitiesResolver } from './legal-entities.resolver';

describe('legalEntitiesResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => legalEntitiesResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
