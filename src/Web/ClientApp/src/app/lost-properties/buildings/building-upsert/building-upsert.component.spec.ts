import { ComponentFixture, TestBed } from '@angular/core/testing';

import { BuildingUpsertComponent } from './building-upsert.component';

describe('BuildingUpsertComponent', () => {
  let component: BuildingUpsertComponent;
  let fixture: ComponentFixture<BuildingUpsertComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BuildingUpsertComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(BuildingUpsertComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
