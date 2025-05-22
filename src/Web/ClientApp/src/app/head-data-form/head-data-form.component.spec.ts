import { ComponentFixture, TestBed } from '@angular/core/testing';

import { HeadDataFormComponent } from './head-data-form.component';

describe('HeadDataFormComponent', () => {
  let component: HeadDataFormComponent;
  let fixture: ComponentFixture<HeadDataFormComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HeadDataFormComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(HeadDataFormComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
