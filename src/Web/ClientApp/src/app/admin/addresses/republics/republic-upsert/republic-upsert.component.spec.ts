import { ComponentFixture, TestBed } from '@angular/core/testing';

import { RepublicUpsertComponent } from './republic-upsert.component';

describe('RepublicUpsertComponent', () => {
  let component: RepublicUpsertComponent;
  let fixture: ComponentFixture<RepublicUpsertComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RepublicUpsertComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(RepublicUpsertComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
