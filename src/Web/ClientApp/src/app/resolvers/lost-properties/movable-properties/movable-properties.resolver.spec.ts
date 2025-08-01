import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { movablePropertiesResolver } from './movable-properties.resolver';

describe('movablePropertiesResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => movablePropertiesResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
