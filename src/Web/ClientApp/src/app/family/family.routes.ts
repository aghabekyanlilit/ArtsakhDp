import { Routes} from "@angular/router";
import {FamilyComponent} from "./family.component";
import {familyMemberResolver} from "../resolvers/family-member/family-member.resolver";
import {HeadDataFormComponent} from "../head-data-form/head-data-form.component";
import {profileResolver} from "../resolvers/profile/profile.resolver";
import {PersonDetailsComponent} from "../shared/person-details/person-details.component";

export const familyRoutes: Routes = [
  {
    path: 'family',
    data: { breadcrumb: 'breadcrumb.family' },
    children: [
      {
        path: '',
        component: FamilyComponent
      },
      {
        path: 'family-member-form',
        loadComponent: () => import('./family-member-form/family-member-form.component')
          .then(x => x.FamilyMemberFormComponent),
        data: { breadcrumb: 'breadcrumb.new' }
      },
      {
        path: 'update/:toPersonId',
        loadComponent: () => import('./family-member-update/family-member-update.component')
          .then(x => x.FamilyMemberUpdateComponent),
        resolve: {data: familyMemberResolver},
        data: { breadcrumb: 'breadcrumb.edit' }
      },
      {
        path: 'head-data-form',
        component: HeadDataFormComponent,
        resolve: {data: profileResolver},
        data: { breadcrumb: 'breadcrumb.dataForm' }
      },
      {
        path: 'member-details',
        component: PersonDetailsComponent,
        data: { breadcrumb: 'PERSON_DYNAMIC' }
      }
    ]
  }
]
