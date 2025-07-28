import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CoOwnerDialogComponent } from './co-owner-dialog.component';

describe('CoOwnerDialogComponent', () => {
  let component: CoOwnerDialogComponent;
  let fixture: ComponentFixture<CoOwnerDialogComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CoOwnerDialogComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(CoOwnerDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
