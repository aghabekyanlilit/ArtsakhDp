import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CertificateAvailabilityComponent } from './certificate-availability.component';

describe('CertificateAvailabilityComponent', () => {
  let component: CertificateAvailabilityComponent;
  let fixture: ComponentFixture<CertificateAvailabilityComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CertificateAvailabilityComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(CertificateAvailabilityComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
