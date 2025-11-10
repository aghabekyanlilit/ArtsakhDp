import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CoOwnersPropertiesComponent } from './co-owners-properties.component';

describe('CoOwnersPropertiesComponent', () => {
  let component: CoOwnersPropertiesComponent;
  let fixture: ComponentFixture<CoOwnersPropertiesComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CoOwnersPropertiesComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(CoOwnersPropertiesComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
