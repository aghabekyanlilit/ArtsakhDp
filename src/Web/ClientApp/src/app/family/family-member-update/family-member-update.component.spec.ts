import { ComponentFixture, TestBed } from '@angular/core/testing';

import { FamilyMemberUpdateComponent } from './family-member-update.component';

describe('FamilyMemberUpdateComponent', () => {
  let component: FamilyMemberUpdateComponent;
  let fixture: ComponentFixture<FamilyMemberUpdateComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FamilyMemberUpdateComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(FamilyMemberUpdateComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
