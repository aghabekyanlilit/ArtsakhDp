import { Routes } from '@angular/router';
import { newsResolver } from '../../resolvers/admin/news/news.resolver';

export const newsRoutes: Routes = [
  {
    path: 'news',
    data: { breadcrumb: 'breadcrumb.news' },
    children: [
      {
        path: '',
        loadComponent: () => import('./news.component').then((r) => r.NewsComponent),
        resolve: { paginatedList: newsResolver },
        runGuardsAndResolvers: 'always',
        data: { breadcrumb: 'breadcrumb.news' },
      },
      {
        path: 'create',
        loadComponent: () =>
          import('./create-news/create-news.component').then((r) => r.CreateNewsComponent),
        data: { breadcrumb: 'breadcrumb.create-news' },
      },
      {
        path: 'create/:id',
        loadComponent: () =>
          import('./create-news/create-news.component').then((r) => r.CreateNewsComponent),
        data: { breadcrumb: 'breadcrumb.create-news' },
      },
    ],
  },
];
