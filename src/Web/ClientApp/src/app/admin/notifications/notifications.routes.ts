import { Routes } from '@angular/router';
import { technicalNotificationsResolver } from '../../resolvers/admin/noitifications/technical-notifications.resolver';
import { personalNotificationResolver } from '../../resolvers/admin/noitifications/personal-notification.resolver';

export const NOTIFICATIONS_ROUTES: Routes = [
  {
    path: 'technical',
    data: { breadcrumb: 'breadcrumb.technical' },
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./technical-notifications/technical-notifications.component').then(
            (x) => x.TechnicalNotificationsComponent,
          ),
        resolve: { paginatedList: technicalNotificationsResolver },
        runGuardsAndResolvers: 'always',
      },
    ],
  },
  {
    path: 'personal',
    data: { breadcrumb: 'breadcrumb.personal' },
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./personal-notifications/personal-notifications.component').then(
            (x) => x.PersonalNotificationsComponent,
          ),
        resolve: { paginatedList: personalNotificationResolver },
        runGuardsAndResolvers: 'always',
      },
    ],
  },
];
