import { ComponentFixture, TestBed } from '@angular/core/testing';

import { MergeDataHistoryComponent } from './merge-data-history.component';

describe('MergeDataHistoryComponent', () => {
  let component: MergeDataHistoryComponent;
  let fixture: ComponentFixture<MergeDataHistoryComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MergeDataHistoryComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(MergeDataHistoryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
