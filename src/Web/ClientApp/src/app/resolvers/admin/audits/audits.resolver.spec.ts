import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { auditsResolver } from './audits.resolver';

describe('auditsResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => auditsResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
