import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PersonLostPropertiesComponent } from './person-lost-properties.component';

describe('PersonLostPropertiesComponent', () => {
  let component: PersonLostPropertiesComponent;
  let fixture: ComponentFixture<PersonLostPropertiesComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PersonLostPropertiesComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(PersonLostPropertiesComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
