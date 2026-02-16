import { ComponentFixture, TestBed } from '@angular/core/testing';

import { TechnicalNotificationsComponent } from './technical-notifications.component';

describe('TechnicalNotificationsComponent', () => {
  let component: TechnicalNotificationsComponent;
  let fixture: ComponentFixture<TechnicalNotificationsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TechnicalNotificationsComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(TechnicalNotificationsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
