import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PersonalNotificationsComponent } from './personal-notifications.component';

describe('PersonalNotificationsComponent', () => {
  let component: PersonalNotificationsComponent;
  let fixture: ComponentFixture<PersonalNotificationsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PersonalNotificationsComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(PersonalNotificationsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
