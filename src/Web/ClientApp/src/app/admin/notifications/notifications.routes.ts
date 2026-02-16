import { Routes } from '@angular/router';

export const NOTIFICATIONS_ROUTES: Routes = [
  {
    path: 'technical',
    data: { breadcrumb: 'breadcrumb.technical' },
    children: [
      {
        path: '',
        loadComponent: () => import('./technical-notifications/technical-notifications.component')
          .then(x => x.TechnicalNotificationsComponent),
       /* resolve: { paginatedList: removedPeopleResolver },
        runGuardsAndResolvers: 'always',*/
      },
    ]
  },
  {
    path: 'personal',
    data: { breadcrumb: 'breadcrumb.personal' },
    children: [
      {
        path: '',
        loadComponent: () => import('./personal-notifications/personal-notifications.component')
          .then(x => x.PersonalNotificationsComponent),
        /* resolve: { paginatedList: removedPeopleResolver },
         runGuardsAndResolvers: 'always',*/
      },
    ]
  },
]
