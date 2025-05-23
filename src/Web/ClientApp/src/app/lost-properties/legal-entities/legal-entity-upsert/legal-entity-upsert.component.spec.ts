import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LegalEntityUpsertComponent } from './legal-entity-upsert.component';

describe('LegalEntityUpsertComponent', () => {
  let component: LegalEntityUpsertComponent;
  let fixture: ComponentFixture<LegalEntityUpsertComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LegalEntityUpsertComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(LegalEntityUpsertComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
