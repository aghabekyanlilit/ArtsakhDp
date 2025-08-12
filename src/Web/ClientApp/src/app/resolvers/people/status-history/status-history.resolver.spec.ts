import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { statusHistoryResolver } from './status-history.resolver';

describe('statusHistoryResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => statusHistoryResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
