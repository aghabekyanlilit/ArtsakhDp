import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ProvinceUpsertComponent } from './province-upsert.component';

describe('ProvinceUpsertComponent', () => {
  let component: ProvinceUpsertComponent;
  let fixture: ComponentFixture<ProvinceUpsertComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProvinceUpsertComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(ProvinceUpsertComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
