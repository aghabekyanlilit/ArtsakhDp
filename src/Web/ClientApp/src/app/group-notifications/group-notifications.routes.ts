import { Routes } from '@angular/router';
import { groupNotificationsResolver } from '../resolvers/group-notifications/group-notifications.resolver';
import { groupNotificationPeopleResolver } from '../resolvers/group-notifications/group-notification-people/group-notification-people.resolver';
import { notificationReceiversResolver } from '../resolvers/group-notifications/notification-receivers/notification-receivers.resolver';

export const notificationsRoutes: Routes = [
  {
    path: 'group-notifications',
    data: { breadcrumb: 'breadcrumb.notifications' },
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./group-notifications.component').then(
            (x) => x.GroupNotificationsComponent,
          ),
        resolve: { paginatedList: groupNotificationsResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange',
      },
      {
        path: 'create',
        loadComponent: () =>
          import('./create-notification/create-notification.component').then(
            (x) => x.CreateNotificationComponent,
          ),
        resolve: { paginatedList: groupNotificationPeopleResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange',
        data: { breadcrumb: 'breadcrumb.create' },
      },
      {
        path: ':id',
        loadComponent: () =>
          import('./notification-details/notification-details.component').then(
            (x) => x.NotificationDetailsComponent,
          ),
        resolve: { paginatedList: notificationReceiversResolver },
        runGuardsAndResolvers: 'paramsOrQueryParamsChange',
        data: { breadcrumb: 'PERSON_DYNAMIC' },
      },
    ],
  },
];
