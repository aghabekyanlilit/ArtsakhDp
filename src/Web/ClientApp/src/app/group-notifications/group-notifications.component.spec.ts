import { ComponentFixture, TestBed } from '@angular/core/testing';

import { GroupNotificationsComponent } from './group-notifications.component';

describe('GroupNotificationsComponent', () => {
  let component: GroupNotificationsComponent;
  let fixture: ComponentFixture<GroupNotificationsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [GroupNotificationsComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(GroupNotificationsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
