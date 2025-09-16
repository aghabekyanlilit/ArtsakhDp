import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CreateCoOwnerDialogComponent } from './create-co-owner-dialog.component';

describe('CreateCoOwnerDialogComponent', () => {
  let component: CreateCoOwnerDialogComponent;
  let fixture: ComponentFixture<CreateCoOwnerDialogComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CreateCoOwnerDialogComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(CreateCoOwnerDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
