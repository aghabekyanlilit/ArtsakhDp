import { CanActivateFn } from '@angular/router';
import {inject} from "@angular/core";
import {map} from "rxjs/operators";
import {LanguageSupportService} from "../services/language-support.service";
import { UsersClient } from '../../web-api-client';

export const permissionGuard: CanActivateFn = (route, state) => {
  const users = inject(UsersClient);
  const languageService = inject(LanguageSupportService);
  const requiredPermission = route.data['permissionAction'];
  const requiredInfo = route.data['permissionInfo'];

  return users.users_GetUserInfo(languageService.currentLanguageEnum).pipe(
    map(res => {
      return res.roles.includes('SuperAdmin') || res.permissions.find(p=>
          p.actionTypes.includes(requiredPermission) && p.informationType == requiredInfo) != null;
    })
  );
};
