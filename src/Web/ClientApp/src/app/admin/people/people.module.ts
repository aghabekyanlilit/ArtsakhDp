import {NgModule} from '@angular/core';
import {CommonModule} from '@angular/common';
import {Routes} from "@angular/router";
import {peopleResolver} from "../../resolvers/people/people.resolver";
import {PeopleComponent} from "./people.component";
import {PersonDetailsComponent} from "../../shared/person-details/person-details.component";
import {StatusHistoryComponent} from "./status-history/status-history.component";
import {statusHistoryResolver} from "../../resolvers/people/status-history/status-history.resolver";
import {PersonLostPropertiesComponent} from "./person-lost-properties/person-lost-properties.component";
import {mergeDataHistoryResolver} from "../../resolvers/admin/merge-data-history/merge-data-history.resolver";
import {removedPeopleResolver} from "../../resolvers/admin/removed-people/removed-people.resolver";
import {DisabledPeopleComponent} from "./disabled-people/disabled-people.component";

@NgModule({
  declarations: [],
  imports: [
    CommonModule
  ]
})
export class PeopleModule {
}

export const PEOPLE_ROUTES: Routes = [
  {
    path: '',
    component: PeopleComponent,
    resolve: { paginatedList: peopleResolver },
    runGuardsAndResolvers: 'always',
  },
  {
    path: 'removed',
    loadComponent: () => import('./removed-people-list/removed-people-list.component')
      .then(x => x.RemovedPeopleListComponent),
    resolve: { paginatedList: removedPeopleResolver },
    runGuardsAndResolvers: 'always',
    data: { breadcrumb: 'breadcrumb.removedPeople'}
  },
  {
    path: 'merge-data',
    loadComponent: () => import('./merge-data/merge-data.component')
      .then(x => x.MergeDataComponent),
    data: { breadcrumb: 'breadcrumb.mergeData' }
  },
  {
    path: 'merge-data/history',
    loadComponent: () => import('./merge-data/merge-data-history/merge-data-history.component')
      .then(x => x.MergeDataHistoryComponent),
    resolve: { paginatedList: mergeDataHistoryResolver },
    runGuardsAndResolvers: 'always',
    data: { breadcrumb: 'breadcrumb.mergeDataHistory' }
  },
  {
    path: 'disabled-people',
    data: { isDisabled: true, breadcrumb: 'breadcrumb.disabledPeople'},
    children: [
      {
        path: '',
        component: DisabledPeopleComponent,
        resolve: { paginatedList: peopleResolver },
        runGuardsAndResolvers: 'always',
      },
      {
        path: ':personId',
        component: PersonDetailsComponent,
        data: { breadcrumb: 'PERSON_DYNAMIC' }
      },
    ]
  },
  {
    path: ':personId',
    component: PersonDetailsComponent,
    data: { breadcrumb: 'PERSON_DYNAMIC' }
  },
  {
    path: ':personId',
    data: { breadcrumb: 'PERSON_DYNAMIC' },
    children: [
      {
        path: 'status-history',
        component: StatusHistoryComponent,
        resolve: { data: statusHistoryResolver },
        runGuardsAndResolvers: 'always'
      },
      {
        path: 'lost-properties',
        component: PersonLostPropertiesComponent,
        runGuardsAndResolvers: 'always'
      }
    ]
  }
]
