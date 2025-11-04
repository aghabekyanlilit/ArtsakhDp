import { TestBed } from '@angular/core/testing';
import { ResolveFn } from '@angular/router';

import { mergeDataHistoryResolver } from './merge-data-history.resolver';

describe('mergeDataHistoryResolver', () => {
  const executeResolver: ResolveFn<boolean> = (...resolverParameters) => 
      TestBed.runInInjectionContext(() => mergeDataHistoryResolver(...resolverParameters));

  beforeEach(() => {
    TestBed.configureTestingModule({});
  });

  it('should be created', () => {
    expect(executeResolver).toBeTruthy();
  });
});
