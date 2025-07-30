import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { landsResolver } from './lands.resolver';

describe('landsResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => landsResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
