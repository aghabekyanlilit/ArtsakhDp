import { Routes } from '@angular/router';

export const newsRoutes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./news.component').then((r) => r.NewsComponent),
    /*    resolve: { paginatedList:  },
    runGuardsAndResolvers: 'always',*/
    data: { breadcrumb: 'breadcrumb.news' },
  },
  {
    path: 'create',
    loadComponent: () =>
      import('./create-news/create-news.component').then(
        (r) => r.CreateNewsComponent,
      ),
    data: { breadcrumb: 'breadcrumb.create-news' },
  },
];
