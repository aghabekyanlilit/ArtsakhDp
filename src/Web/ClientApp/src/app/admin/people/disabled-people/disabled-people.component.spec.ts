import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DisabledPeopleComponent } from './disabled-people.component';

describe('DisabledPeopleComponent', () => {
  let component: DisabledPeopleComponent;
  let fixture: ComponentFixture<DisabledPeopleComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DisabledPeopleComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(DisabledPeopleComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
