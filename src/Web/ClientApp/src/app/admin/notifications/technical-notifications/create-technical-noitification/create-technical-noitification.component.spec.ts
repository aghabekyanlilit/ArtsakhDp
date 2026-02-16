import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CreateTechnicalNoitificationComponent } from './create-technical-noitification.component';

describe('CreateTechnicalNoitificationComponent', () => {
  let component: CreateTechnicalNoitificationComponent;
  let fixture: ComponentFixture<CreateTechnicalNoitificationComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CreateTechnicalNoitificationComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(CreateTechnicalNoitificationComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
