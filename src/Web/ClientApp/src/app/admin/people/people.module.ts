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
    //data: { status: VerificationStatus.None },
    runGuardsAndResolvers: 'always',
  },
  {
    path: 'removed',
    loadComponent: () => import('./removed-people-list/removed-people-list.component')
      .then(x => x.RemovedPeopleListComponent),
    resolve: { paginatedList: removedPeopleResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: 'merge-data',
    loadComponent: () => import('./merge-data/merge-data.component')
      .then(x => x.MergeDataComponent),
  },
  {
    path: 'merge-data/history',
    loadComponent: () => import('./merge-data/merge-data-history/merge-data-history.component')
      .then(x => x.MergeDataHistoryComponent),
    resolve: { paginatedList: mergeDataHistoryResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: ':personId',
    component: PersonDetailsComponent
  },
  {
    path: 'status-history/:personId',
    component: StatusHistoryComponent,
    resolve: { paginatedList: statusHistoryResolver },
    runGuardsAndResolvers: 'always'
  },
  {
    path: ':personId/lost-properties',
    component: PersonLostPropertiesComponent,
    runGuardsAndResolvers: 'always'
  }
]
