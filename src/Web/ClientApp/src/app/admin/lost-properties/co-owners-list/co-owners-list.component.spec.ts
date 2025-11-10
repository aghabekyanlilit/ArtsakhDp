import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CoOwnersListComponent } from './co-owners-list.component';

describe('CoOwnersListComponent', () => {
  let component: CoOwnersListComponent;
  let fixture: ComponentFixture<CoOwnersListComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CoOwnersListComponent]
    })
    .compileComponents();

    fixture = TestBed.createComponent(CoOwnersListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
