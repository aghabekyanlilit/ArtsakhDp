import { TestBed } from '@angular/core/testing';

import { LostPropertiesService } from './lost-properties.service';

describe('LostPropertiesService', () => {
  let service: LostPropertiesService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(LostPropertiesService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
