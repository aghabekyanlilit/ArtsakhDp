import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MovablePropertyUpsertComponent } from './movable-property-upsert.component';

describe('MovablePropertyUpsertComponent', () => {
  let component: MovablePropertyUpsertComponent;
  let fixture: ComponentFixture<MovablePropertyUpsertComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MovablePropertyUpsertComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(MovablePropertyUpsertComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
