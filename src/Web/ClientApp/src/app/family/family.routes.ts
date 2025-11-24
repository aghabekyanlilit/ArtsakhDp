import { Routes} from "@angular/router";
import {FamilyComponent} from "./family.component";
import {familyMemberResolver} from "../resolvers/family-member/family-member.resolver";

export const familyRoutes: Routes = [
  {
    path: 'family',
    component: FamilyComponent,
    data: { breadcrumb: 'Family' }
  },
  {
    path: 'family/family-member-form',
    loadComponent: () => import('./family-member-form/family-member-form.component')
      .then(x => x.FamilyMemberFormComponent),
    data: { breadcrumb: 'Create family member' }
  },
  {
    path: 'family/:toPersonId/update',
    loadComponent: () => import('./family-member-update/family-member-update.component')
      .then(x => x.FamilyMemberUpdateComponent),
    resolve: {data: familyMemberResolver},
    data: { breadcrumb: 'Update family member' }
  },
]
