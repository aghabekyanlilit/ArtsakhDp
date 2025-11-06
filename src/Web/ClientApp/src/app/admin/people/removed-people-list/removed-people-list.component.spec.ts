import { ComponentFixture, TestBed } from '@angular/core/testing';

import { RemovedPeopleListComponent } from './removed-people-list.component';

describe('RemovedPeopleListComponent', () => {
  let component: RemovedPeopleListComponent;
  let fixture: ComponentFixture<RemovedPeopleListComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RemovedPeopleListComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(RemovedPeopleListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
