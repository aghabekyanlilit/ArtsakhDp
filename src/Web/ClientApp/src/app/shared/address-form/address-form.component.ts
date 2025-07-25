import {Component, inject, Input, OnInit} from '@angular/core';
import {MatFormFieldModule} from "@angular/material/form-field";
import {MatSelectModule} from "@angular/material/select";
import {MatInput} from "@angular/material/input";
import {FormGroup, ReactiveFormsModule} from "@angular/forms";
import {NgClass, NgFor, NgIf} from "@angular/common";
import {TranslateModule} from "@ngx-translate/core";
import {AddressService} from "./address.service";
import {tap} from "rxjs/operators";
import {Language} from "../../web-api-client";
import { LanguageSupportService } from '../../core/services/language-support.service';


@Component({
  selector: 'app-address-form',
  standalone: true,
  imports: [MatFormFieldModule, MatSelectModule, MatInput, ReactiveFormsModule, TranslateModule, NgFor, NgIf, NgClass],
  templateUrl: './address-form.component.html',
  styleUrl: './address-form.component.css'
})
export class AddressFormComponent implements OnInit {
  @Input() formGroup!: FormGroup;
  @Input() excludeArtsakh?: boolean;
  @Input() showStreetAndNumberField?: boolean = true;
  @Input() columnStyle?: boolean;

  republics: any[] = [];
  provinces: any[] = [];
  communities: any[] = [];
  #address = inject(AddressService);
  #languageService = inject(LanguageSupportService);
  private currentLanguage: Language;

  ngOnInit(): void {
    this.currentLanguage = this.#languageService.currentLanguageEnum;

    this.loadRepublics();
    this.loadFormAddress();

    this.formGroup.get('republicId')!.valueChanges.subscribe(republicId => {
      this.formGroup.get('provinceId')!.reset();
      this.formGroup.get('communityId')!.reset();
      this.provinces = [];
      this.communities = [];

      if (republicId) {
        this.loadProvinces(republicId);
      }
    });

    this.formGroup.get('provinceId')!.valueChanges.subscribe(provinceId => {
      this.formGroup.get('communityId')!.reset();
      this.communities = [];

      if (provinceId) {
        this.loadCommunities(provinceId);
      }
    });
  }
  loadFormAddress(){
    this.formGroup.value.republicId ? this.loadProvinces(this.formGroup.value.republicId) : '';
    this.formGroup.value.provinceId ? this.loadCommunities(this.formGroup.value.provinceId) : '';
  }

  loadRepublics() {
    this.#address.getRepublics(this.currentLanguage, this.excludeArtsakh, 1, 10000000).pipe(
      tap(republics => {
        this.republics = republics.items;
      })
    ).subscribe();
  }

  loadProvinces(republicId: any) {
    this.#address.getProvincesByRepublic(republicId, this.currentLanguage).pipe(
      tap(provinces => {
        this.provinces = provinces;
      })
    ).subscribe();
  }

  loadCommunities(provinceId: any) {
    this.#address.getCommunitiesByProvince(provinceId, this.currentLanguage, 1, 100000).pipe(
      tap(communities => {
        this.communities = communities;
      })
    ).subscribe();
  }
}
