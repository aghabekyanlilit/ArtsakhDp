import { Directive, inject, input, OnInit, TemplateRef, ViewContainerRef} from '@angular/core';
import {ActionType, InformationType} from "../../../auth-api-client";
import {UserService} from "../../../admin/user/user.service";

export type RoleType = 'SuperAdmin' | 'Admin' | 'Coordinator' | 'Operator' | 'Secretary' | 'All';

@Directive({
  selector: '[hasPermission]',
  standalone: true
})
export class HasPermissionDirective implements OnInit{
  private templateRef = inject(TemplateRef);
  private viewContainerRef = inject(ViewContainerRef);
  private user = inject(UserService).user;
  public hasPermission = input<RoleType[]>();
  public hasPermissionActionType = input<ActionType>(null);
  public hasPermissionInformationType = input<InformationType>();
  public hasPermissionShow = input<boolean | null>(null);
  public hasPermissionDir = input<'back' | 'ahead'>();

  ngOnInit() {
    if (this.checkPermissions()) {
      this.viewContainerRef.createEmbeddedView(this.templateRef);
    }
  }

  checkPermissions(){
    if(this.user.roles.includes('SuperAdmin'))
      return true;

    if(!this.hasPermission().includes('Operator') || this.hasPermissionDir() == 'back'
      && this.user.roles.some(r => r == 'Admin' || r == 'Coordinator')){
      return this.user.permissions.some(p => p.informationType === this.hasPermissionInformationType())
        && this.user.roles.some(r => r == 'Admin' || r == 'Coordinator') && this.hasPermissionShow();
    }

    if(!this.hasPermissionActionType())
      return this.user.permissions.some(p => p.informationType === this.hasPermissionInformationType())
        && this.user.roles.some(r => this.hasPermission().includes(r)) && this.hasPermissionShow()

    return this.user.permissions.some(p => p.informationType === this.hasPermissionInformationType()
      && p.actionTypes.includes(this.hasPermissionActionType()))
      && this.user.roles.some(r => this.hasPermission().includes(r))
      && this.hasPermissionShow()
  }
}
