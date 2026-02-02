import {Injectable} from '@angular/core';
import {Router} from "@angular/router";
import {OidcSecurityService} from "angular-auth-oidc-client";
import {HubService} from "./services/hub.service";

@Injectable()
export class AppInitializeService {

  constructor(
    private oidc: OidcSecurityService,
    private router: Router,
    private hubService: HubService
  ) {
  }

  Init() {
    return new Promise<void>((resolve, reject) => {

      this.oidc.checkAuth().subscribe((loginResponse) => {

        if (loginResponse.isAuthenticated) {

          this.oidc.getAccessToken().subscribe(token => {

            if (!token) {
              this.authorize();
            }

            this.oidc.userData$.subscribe(user => console.log(user));

            console.log("TOKEN", token);
            const returnPath = localStorage.getItem("return_path");
            const returnParams = localStorage.getItem("return_params");

            resolve();

            if (returnPath) {
              localStorage.removeItem("return_path")
              localStorage.removeItem("return_params")
              this.router.navigate(
                [returnPath.replace("/app", '')],
                {queryParams: this.parseQueryParams(returnParams)}
              ).then();
            }

            this.hubService.connect()

          }, error => {
            this.authorize();
          });
        } else {
          this.authorize();
        }
      }, error => {
        console.log(error)
      });
    })
      .catch(error => {
        console.error("Error during initialization:", error);
      });
  }

  private authorize(): void {
    localStorage.setItem("return_path", location.pathname);
    localStorage.setItem("return_params", location.search);
    setTimeout(() => this.oidc.authorize());
  }

  private parseQueryParams(query: string | null): { [key: string]: string } {
    if (!query) {
      return {};
    }

    if (query.startsWith('?')) {
      query = query.substring(1);
    }

    const pairs = query.split('&');
    return pairs.reduce((acc: any, pair) => {
      const [key, value] = pair.split('=');
      acc[key] = decodeURIComponent(value || '');
      return acc;
    }, {});
  }
}
