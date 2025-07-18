import {NgModule} from '@angular/core';
import {CommonModule} from '@angular/common';
import {Routes} from "@angular/router";
import {peopleResolver} from "../../resolvers/people/people.resolver";
import {PeopleComponent} from "./people.component";
import {PersonDetailsComponent} from "../../shared/person-details/person-details.component";
import { UserProgressStatus } from '../../web-api-client';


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
    data: { userProgressStatus: UserProgressStatus.InitialProfileCompleted },
    runGuardsAndResolvers: 'always',
  },
  {path: ':personId', component: PersonDetailsComponent}
]
