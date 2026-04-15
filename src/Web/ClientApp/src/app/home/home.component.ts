import { Component, inject } from '@angular/core';
import { UserStateService } from '../core/services/user-state.service';

@Component({
  selector: 'app-home',
  templateUrl: './home.component.html',
})
export class HomeComponent {
  #user = inject(UserStateService).user;

  get isAdmin() {
    return (
      this.#user()?.roles.includes('Admin') ||
      this.#user()?.roles.includes('SuperAdmin') ||
      this.#user()?.roles.includes('Coordinator')
    );
  }
}
