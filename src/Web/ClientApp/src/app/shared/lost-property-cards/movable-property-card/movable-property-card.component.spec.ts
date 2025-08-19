import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MovablePropertyCardComponent } from './movable-property-card.component';

describe('MovablePropertyCardComponent', () => {
  let component: MovablePropertyCardComponent;
  let fixture: ComponentFixture<MovablePropertyCardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MovablePropertyCardComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(MovablePropertyCardComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
