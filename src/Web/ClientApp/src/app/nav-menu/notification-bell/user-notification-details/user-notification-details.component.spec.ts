import { ComponentFixture, TestBed } from '@angular/core/testing';

import { UserNotificationDetailsComponent } from './user-notification-details.component';

describe('UserNotificationDetailsComponent', () => {
  let component: UserNotificationDetailsComponent;
  let fixture: ComponentFixture<UserNotificationDetailsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [UserNotificationDetailsComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(UserNotificationDetailsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
