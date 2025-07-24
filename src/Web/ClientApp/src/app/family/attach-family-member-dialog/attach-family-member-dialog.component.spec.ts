import { ComponentFixture, TestBed } from '@angular/core/testing';

import { AttachFamilyMemberDialogComponent } from './attach-family-member-dialog.component';

describe('AttachFamilyMemberDialogComponent', () => {
  let component: AttachFamilyMemberDialogComponent;
  let fixture: ComponentFixture<AttachFamilyMemberDialogComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AttachFamilyMemberDialogComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(AttachFamilyMemberDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
