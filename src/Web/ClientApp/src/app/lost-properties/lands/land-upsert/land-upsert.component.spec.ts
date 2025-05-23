import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LandUpsertComponent } from './land-upsert.component';

describe('LandUpsertComponent', () => {
  let component: LandUpsertComponent;
  let fixture: ComponentFixture<LandUpsertComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LandUpsertComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(LandUpsertComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
