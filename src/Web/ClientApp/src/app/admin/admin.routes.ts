import { Routes } from '@angular/router';
import { auditsResolver } from '../resolvers/admin/audits/audits.resolver';
import { superAdminGuard } from '../core/guard/superadmin.guard';
import { familyResolver } from '../resolvers/admin/family/family.resolver';
import { actionHistoryResolver } from '../resolvers/admin/action-history/action-history.resolver';
import { coOwnersListResolver } from '../resolvers/admin/lost-properties/co-owners-list/co-owners-list.resolver';
import { familyMemberResolver } from '../resolvers/family-member/family-member.resolver';
import { HeadDataFormComponent } from '../head-data-form/head-data-form.component';
import { profileResolver } from '../resolvers/profile/profile.resolver';
import { PersonDetailsComponent } from '../shared/person-details/person-details.component';
import { notificationsRoutes } from '../group-notifications/group-notifications.routes';
import { ChatSupportComponent } from './chat-support/chat-support.component';
import { ChatComponent } from './chat-support/chat/chat.component';
import { EmptyChatComponent } from './chat-support/empty-chat/empty-chat.component';

export const adminRoutes: Routes = [
  {
    path: 'admin',
    data: { breadcrumb: 'admin' },
    children: [
      {
        path: 'employees',
        loadChildren: () =>
          import('./employees/employees.module').then(
            (file) => file.EMPLOYEE_ROUTES,
          ),
        data: { breadcrumb: 'breadcrumb.employees' },
      },
      {
        path: 'people',
        data: { breadcrumb: 'breadcrumb.people' },
        loadChildren: () =>
          import('./people/people.module').then((file) => file.PEOPLE_ROUTES),
      },
      {
        path: 'action-history',
        loadComponent: () =>
          import('./action-history/action-history.component').then(
            (x) => x.ActionHistoryComponent,
          ),
        resolve: { paginatedList: actionHistoryResolver },
        runGuardsAndResolvers: 'always',
        data: { breadcrumb: 'breadcrumb.actionHistory' },
      },
      {
        path: 'lost-properties',
        data: { breadcrumb: 'breadcrumb.lostProperties' },
        loadChildren: () =>
          import('./lost-properties/lost-properties.routes').then(
            (l) => l.lostPropertiesRoutes,
          ),
      },
      {
        path: 'audit',
        loadComponent: () =>
          import('./audit/audit.component').then((a) => a.AuditComponent),
        resolve: { paginatedList: auditsResolver },
        runGuardsAndResolvers: 'always',
        data: { breadcrumb: 'breadcrumb.audit' },
        //canActivate: [superAdminGuard],
      },
      {
        path: 'family',
        data: { breadcrumb: 'breadcrumb.family' },
        children: [
          {
            path: '',
            runGuardsAndResolvers: 'always',
            loadComponent: () =>
              import('./family/family.component').then(
                (f) => f.FamilyComponent,
              ),
            resolve: { paginatedList: familyResolver },
          },
          {
            path: ':id',
            data: { breadcrumb: 'PERSON_DYNAMIC' },
            children: [
              {
                path: '',
                loadComponent: () =>
                  import('./family/family-details/family-details.component').then(
                    (f) => f.FamilyDetailsComponent,
                  ),
              },
              {
                path: 'family-member-form',
                loadComponent: () =>
                  import('../family/family-member-form/family-member-form.component').then(
                    (x) => x.FamilyMemberFormComponent,
                  ),
              },
              {
                path: 'update/:toPersonId',
                loadComponent: () =>
                  import('../family/family-member-update/family-member-update.component').then(
                    (x) => x.FamilyMemberUpdateComponent,
                  ),
                resolve: { data: familyMemberResolver },
              },
              {
                path: 'head-data-form',
                component: HeadDataFormComponent,
                resolve: { data: profileResolver },
              },
              {
                path: 'member-details',
                component: PersonDetailsComponent,
              },
            ],
          },
        ],
      },
      {
        path: 'addresses',
        loadChildren: () =>
          import('./addresses/addresses.routes').then((a) => a.addresses),
      },
      {
        path: 'co-owners',
        data: { breadcrumb: 'breadcrumb.coOwners' },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./lost-properties/co-owners-list/co-owners-list.component').then(
                (x) => x.CoOwnersListComponent,
              ),
            resolve: { paginatedList: coOwnersListResolver },
            runGuardsAndResolvers: 'always',
          },
          {
            path: ':id',
            data: { breadcrumb: 'PERSON_DYNAMIC' },
            loadComponent: () =>
              import('./lost-properties/co-owners-list/co-owners-properties/co-owners-properties.component').then(
                (x) => x.CoOwnersPropertiesComponent,
              ),
          },
        ],
      },
      {
        path: 'chat-support',
        component: ChatSupportComponent,
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./chat-support/empty-chat/empty-chat.component').then(
                (x) => x.EmptyChatComponent,
              ),
          },
          {
            path: ':id',
            runGuardsAndResolvers: 'always',
            loadComponent: () =>
              import('./chat-support/chat/chat.component').then(
                (x) => x.ChatComponent,
              ),
          },
        ],
      },
      {
        path: 'notifications',
        data: { breadcrumb: 'breadcrumb.notifications' },
        loadChildren: () =>
          import('./notifications/notifications.routes').then((file) => file.NOTIFICATIONS_ROUTES),
      },
      ...notificationsRoutes,
    ],
  },
];
