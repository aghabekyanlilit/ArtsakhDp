import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MovablePropertiesComponent } from './movable-properties.component';

describe('MovablePropertiesComponent', () => {
  let component: MovablePropertiesComponent;
  let fixture: ComponentFixture<MovablePropertiesComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MovablePropertiesComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(MovablePropertiesComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
