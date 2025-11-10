import { TestBed } from '@angular/core/testing';

import { CoOwnersListService } from './co-owners-list.service';

describe('CoOwnersListService', () => {
  let service: CoOwnersListService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(CoOwnersListService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
