import {Directive, inject, input, OnInit, signal, TemplateRef, ViewContainerRef} from '@angular/core';
import {UserService} from "../../../admin/user/user.service";
import { ActionType, InformationType } from '../../../web-api-client';

export type RoleType = 'SuperAdmin' | 'Admin' | 'Coordinator' | 'Operator' | 'Secretary';

@Directive({
  selector: '[hasPermission]',
  standalone: true,
  exportAs: 'hasPermission'
})
export class HasPermissionDirective implements OnInit{
  private templateRef = inject(TemplateRef);
  private viewContainerRef = inject(ViewContainerRef);
  private user = inject(UserService).user;
  public hasPermission = input<RoleType[]>();
  public hasPermissionActionType = input<ActionType>(null);
  public hasPermissionInformationType = input<InformationType>();
  public hasPermissionShow = input<boolean>(false);
  public hasPermissionRejection = input<boolean>(false);
  public showControl = signal(false);

  ngOnInit() {
    if (this.checkPermissions()) {
      this.showControl.set(true);
      this.viewContainerRef.createEmbeddedView(this.templateRef);
    }
  }

  checkPermissions(){
    if(this.user.roles.includes('Secretary')) return false;

    if(this.user.roles.includes('SuperAdmin'))
      return this.hasPermissionShow();

    if(this.hasPermissionActionType() == ActionType.None || this.hasPermissionActionType() == ActionType.Reject){
      if(!this.hasPermission().includes('Operator') ){
        return this.user.roles.some(r => r == 'Admin' || r == 'Coordinator') && this.hasPermissionShow()
          && this.user.permissions.some(p => p.informationType === this.hasPermissionInformationType())
          && (this.hasPermissionRejection()
            ? this.user.permissions.some(p => p.actionTypes.includes(ActionType.Reject)) : true);
      }
    }

    if(!this.hasPermission().includes('Operator') ){
      return this.user.roles.some(r => r == 'Admin' || r == 'Coordinator') && this.hasPermissionShow()
        && this.user.permissions.some(p => p.informationType === this.hasPermissionInformationType()
          && p.actionTypes.includes(this.hasPermissionActionType())) && this.hasPermissionShow();
    }

    return this.user.permissions.some(p => p.informationType === this.hasPermissionInformationType()
      && p.actionTypes.includes(this.hasPermissionActionType())) && this.hasPermissionShow()
      && (this.hasPermissionRejection()
        ? this.user.permissions.some(p => p.actionTypes.includes(ActionType.Reject)) : true);
  }
}
