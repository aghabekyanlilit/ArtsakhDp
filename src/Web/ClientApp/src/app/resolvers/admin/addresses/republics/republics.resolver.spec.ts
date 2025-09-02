import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { republicsResolver } from './republics.resolver';

describe('republicsResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => republicsResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
