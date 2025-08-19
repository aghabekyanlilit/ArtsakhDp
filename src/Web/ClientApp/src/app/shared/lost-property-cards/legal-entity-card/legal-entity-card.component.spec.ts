import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LegalEntityCardComponent } from './legal-entity-card.component';

describe('LegalEntityCardComponent', () => {
  let component: LegalEntityCardComponent;
  let fixture: ComponentFixture<LegalEntityCardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LegalEntityCardComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(LegalEntityCardComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
