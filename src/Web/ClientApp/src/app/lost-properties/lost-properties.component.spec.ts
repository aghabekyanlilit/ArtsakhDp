import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LostPropertiesComponent } from './lost-properties.component';

describe('LostPropertiesComponent', () => {
  let component: LostPropertiesComponent;
  let fixture: ComponentFixture<LostPropertiesComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LostPropertiesComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(LostPropertiesComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
