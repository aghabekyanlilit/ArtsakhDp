import { inject, Injectable } from '@angular/core';
import { ActivatedRoute, NavigationEnd, Router } from '@angular/router';
import { filter, map } from 'rxjs/operators';
import { BehaviorSubject, combineLatest } from 'rxjs';
import { VerificationStatus } from '../../web-api-client';
import { TranslateService } from '@ngx-translate/core';

export interface Breadcrumb {
  label: string;
  url: string;
}

@Injectable({
  providedIn: 'root',
})
export class BreadcrumbService {
  private router = inject(Router);
  private activatedRoute = inject(ActivatedRoute);
  private translateService = inject(TranslateService);
  personNameSubject = new BehaviorSubject<string | null>(null);
  personName$ = this.personNameSubject.asObservable();

  setPersonName(name: string) {
    this.personNameSubject.next(name);
  }

  breadcrumbs$ = combineLatest([
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map(() => {
        const crumbs = this.buildBreadcrumbs(this.activatedRoute.root);

        // ⬅️ Always prepend Home
        return crumbs.length > 0 ? [{ label: 'Home', url: '/' }, ...crumbs] : crumbs;
      }),
    ),
    this.personName$,
  ]).pipe(
    map(([crumbs, personName]) => {
      return crumbs.map((crumb) => {
        if (crumb.label === 'PERSON_DYNAMIC' && personName) {
          return { ...crumb, label: personName };
        }
        return crumb;
      });
    }),
  );

  private buildBreadcrumbs(
    route: ActivatedRoute,
    url: string = '',
    breadcrumbs: Breadcrumb[] = [],
  ): Breadcrumb[] {
    const routeConfig = route.routeConfig;

    if (routeConfig?.data?.['breadcrumb']) {
      let label = routeConfig.data['breadcrumb'];

      // If using dynamic username
      if (label === 'PERSON_DYNAMIC') {
        const person = route.snapshot.data['data'];
        if (person) {
          label = `${person.firstName} ${person.lastName}`;
        }
      }

      if (label === 'HEAD_DATA_FORM_DYNAMIC') {
        const person = route.snapshot.data['data'];
        if (person && person.verificationStatus !== VerificationStatus.None) {
          label = 'breadcrumb.edit';
        } else {
          label = null;
        }
      }

      if (label === 'HEAD_DATA_FORM_DYNAMIC_ADMIN') {
        const person = route.snapshot.data['data'];
        if (person && person.verificationStatus !== VerificationStatus.None) {
          label = 'breadcrumb.edit';
        } else {
          label = 'breadcrumb.dataForm';
        }
      }

      if (label === 'FAMILY_MEMBER_UPDATE_DYNAMIC') {
        const person = route.snapshot.data['data'];
        if (person) {
          const translatedBase = this.translateService.instant('breadcrumb.family-member-update');
          label = `${translatedBase} > ${person.firstName} ${person.lastName}`;
        }
      }

      if (!label) {
        if (route.firstChild) {
          return this.buildBreadcrumbs(route.firstChild, url, breadcrumbs);
        }
        return breadcrumbs;
      }

      const path = route.snapshot.url.map(segment => segment.path).join('/');
      const nextUrl = path ? `${url}/${path}` : url;

      const breadcrumb = {
        label: label,
        url: nextUrl,
      };

      if (label != 'admin') breadcrumbs.push(breadcrumb);

      url = nextUrl;
    }

    if (route.firstChild) {
      return this.buildBreadcrumbs(route.firstChild, url, breadcrumbs);
    }

    return breadcrumbs;
  }
}
