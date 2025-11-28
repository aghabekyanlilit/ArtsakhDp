import {Routes} from "@angular/router";
import {republicsResolver} from "../../resolvers/admin/addresses/republics/republics.resolver";
import {provincesResolver} from "../../resolvers/admin/addresses/provinces/provinces.resolver";
import {communitiesResolver} from "../../resolvers/admin/addresses/communities/communities.resolver";

export const addresses: Routes = [
  {
    path: 'republics',
    loadComponent: () => import('./republics/republics.component')
      .then(r => r.RepublicsComponent),
    resolve: { paginatedList: republicsResolver },
    runGuardsAndResolvers: 'always',
    data: { breadcrumb: 'breadcrumb.republics' }
  },
  {
    path: 'provinces',
    loadComponent: () => import('./provinces/provinces.component')
      .then(p => p.ProvincesComponent),
    resolve: { paginatedList: provincesResolver },
    runGuardsAndResolvers: 'always',
    data: { breadcrumb: 'breadcrumb.provinces' }
  },
  {
    path: 'communities',
    loadComponent: () => import('./communities/communities.component').then(c => c.CommunitiesComponent),
    resolve: { paginatedList: communitiesResolver },
    runGuardsAndResolvers: 'always',
    data: { breadcrumb: 'breadcrumb.communities' }
  }
]
