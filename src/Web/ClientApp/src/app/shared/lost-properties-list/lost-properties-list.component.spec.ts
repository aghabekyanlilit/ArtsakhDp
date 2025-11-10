import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LostPropertiesListComponent } from './lost-properties-list.component';

describe('LostPropertiesListComponent', () => {
  let component: LostPropertiesListComponent;
  let fixture: ComponentFixture<LostPropertiesListComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LostPropertiesListComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(LostPropertiesListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
