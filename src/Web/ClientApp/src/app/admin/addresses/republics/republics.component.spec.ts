import { ComponentFixture, TestBed } from '@angular/core/testing';

import { RepublicsComponent } from './republics.component';

describe('RepublicsComponent', () => {
  let component: RepublicsComponent;
  let fixture: ComponentFixture<RepublicsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RepublicsComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(RepublicsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
