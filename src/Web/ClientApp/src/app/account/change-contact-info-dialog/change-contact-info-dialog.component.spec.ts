import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ChangeContactInfoDialogComponent } from './change-contact-info-dialog.component';

describe('ChangeContactInfoDialogComponent', () => {
  let component: ChangeContactInfoDialogComponent;
  let fixture: ComponentFixture<ChangeContactInfoDialogComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ChangeContactInfoDialogComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(ChangeContactInfoDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
