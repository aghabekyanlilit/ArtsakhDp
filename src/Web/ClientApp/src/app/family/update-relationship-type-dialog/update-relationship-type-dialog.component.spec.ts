import { ComponentFixture, TestBed } from '@angular/core/testing';

import { UpdateRelationshipTypeDialogComponent } from './update-relationship-type-dialog.component';

describe('UpdateRelationshipTypeDialogComponent', () => {
  let component: UpdateRelationshipTypeDialogComponent;
  let fixture: ComponentFixture<UpdateRelationshipTypeDialogComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [UpdateRelationshipTypeDialogComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(UpdateRelationshipTypeDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
