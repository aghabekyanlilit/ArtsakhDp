import { ComponentFixture, TestBed } from '@angular/core/testing';

import { VerifyPhoneNumberComponent } from './verify-phone-number.component';

describe('VerifyCodeComponent', () => {
  let component: VerifyPhoneNumberComponent;
  let fixture: ComponentFixture<VerifyPhoneNumberComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [VerifyPhoneNumberComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(VerifyPhoneNumberComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
