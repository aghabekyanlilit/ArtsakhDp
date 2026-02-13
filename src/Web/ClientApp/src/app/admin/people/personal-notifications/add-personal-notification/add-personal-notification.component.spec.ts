import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AddPersonalNotificationComponent } from './add-personal-notification.component';

describe('AddPersonalNotificationComponent', () => {
  let component: AddPersonalNotificationComponent;
  let fixture: ComponentFixture<AddPersonalNotificationComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AddPersonalNotificationComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AddPersonalNotificationComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
