import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TechnicalNoitificationPopupComponent } from './technical-noitification-popup.component';

describe('TechnicalNoitificationPopupComponent', () => {
  let component: TechnicalNoitificationPopupComponent;
  let fixture: ComponentFixture<TechnicalNoitificationPopupComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TechnicalNoitificationPopupComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(TechnicalNoitificationPopupComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
