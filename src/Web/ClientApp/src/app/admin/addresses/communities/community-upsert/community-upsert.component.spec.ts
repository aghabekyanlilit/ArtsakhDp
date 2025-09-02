import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CommunityUpsertComponent } from './community-upsert.component';

describe('CommunityUpsertComponent', () => {
  let component: CommunityUpsertComponent;
  let fixture: ComponentFixture<CommunityUpsertComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CommunityUpsertComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(CommunityUpsertComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
