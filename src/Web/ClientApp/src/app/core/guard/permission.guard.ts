import { CanActivateFn } from '@angular/router';
import {inject} from "@angular/core";
import {map} from "rxjs/operators";
import {LanguageSupportService} from "../services/language-support.service";
import { UserStateService } from '../services/user-state.service';

export const permissionGuard: CanActivateFn = (route, state) => {
  const userService = inject(UserStateService);
  const languageService = inject(LanguageSupportService);
  const requiredPermission = route.data['permissionAction'];
  const requiredInfo = route.data['permissionInfo'];

  return userService.loadUser().pipe(
    map(res => {
      return res.roles.includes('SuperAdmin') || res.permissions.find(p=>
          p.actionTypes.includes(requiredPermission) && p.informationType == requiredInfo) != null;
    })
  );
};
