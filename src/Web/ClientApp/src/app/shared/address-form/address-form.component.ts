import { Component, DestroyRef, inject, Input, OnInit, output } from '@angular/core';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatInput } from '@angular/material/input';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { NgClass, NgFor, NgIf } from '@angular/common';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { AddressService } from './address.service';
import { tap } from 'rxjs/operators';
import {
  CommunityResponse,
  Language,
  ProvinceResponse,
  RepublicFilter,
  RepublicResponse,
} from '../../web-api-client';
import { LanguageSupportService } from '../../core/services/language-support.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatIcon } from '@angular/material/icon';
import { MatIconButton } from '@angular/material/button';
import { Subject, takeUntil } from 'rxjs';

export class AddressName {
  republic: string;
  province: string;
  community: string;
}

@Component({
  selector: 'app-address-form',
  standalone: true,
  imports: [
    MatFormFieldModule,
    MatSelectModule,
    MatInput,
    ReactiveFormsModule,
    TranslateModule,
    NgFor,
    NgIf,
    NgClass,
    MatIcon,
    MatIconButton,
  ],
  templateUrl: './address-form.component.html',
  styleUrl: './address-form.component.css',
})
export class AddressFormComponent implements OnInit {
  @Input() republicFilter: RepublicFilter = RepublicFilter.All;
  @Input() showStreetAndNumberField?: boolean = true;
  @Input() columnStyle?: boolean;

  addressChanges = output<AddressName>();
  addressName = new AddressName();
  readonly destroyRef = inject(DestroyRef);

  republics: any[] = [];
  provinces: any[] = [];
  communities: any[] = [];
  #address = inject(AddressService);
  #languageService = inject(LanguageSupportService);
  #translateService = inject(TranslateService);
  private currentLanguage: Language;
  private _formGroup!: FormGroup;
  #formGroupDestroy$ = new Subject<void>();
  #requestDestroy$ = new Subject<void>();

  @Input() set formGroup(value: FormGroup) {
    this.#formGroupDestroy$.next();
    this._formGroup = value;

    if (value) {
      this.#requestDestroy$.next();
      this.setupFormSubscriptions();

      if (!value.get('republicId')?.value) {
        this.provinces = [];
        this.communities = [];
        this.addressName = new AddressName();
      } else if (!value.get('provinceId')?.value) {
        this.communities = [];
        this.addressName.community = '';
      }
    }
  }

  get formGroup(): FormGroup {
    return this._formGroup;
  }

  ngOnInit(): void {
    this.currentLanguage = this.#languageService.currentLanguageEnum;

    this.#translateService.onLangChange
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        tap((_) => {
          this.#requestDestroy$.next();
          this.currentLanguage = this.#languageService.currentLanguageEnum;

          this.loadRepublics();

          const republicId = this.formGroup.get('republicId')?.value;
          const provinceId = this.formGroup.get('provinceId')?.value;

          if (republicId) {
            this.loadProvinces(republicId, true);
          } else {
            this.provinces = [];
            this.formGroup.get('provinceId')!.reset({ emitEvent: false });
            this.addressName.province = '';
          }

          if (provinceId) {
            this.loadCommunities(provinceId, true);
          } else {
            this.communities = [];
            this.formGroup.get('communityId')!.reset({ emitEvent: false });
            this.addressName.community = '';
          }
        }),
      )
      .subscribe();

    this.loadRepublics();
    this.loadFormAddress();
  }

  setupFormSubscriptions() {
    this.formGroup
      .get('republicId')!
      .valueChanges.pipe(
        takeUntil(this.#formGroupDestroy$),
        takeUntilDestroyed(this.destroyRef),
        tap((republicId) => {
          this.formGroup.get('provinceId')!.reset();
          this.formGroup.get('communityId')!.reset();
          this.provinces = [];
          this.communities = [];

          if (republicId) {
            this.addressName.republic = this.republics.find(
              (r: RepublicResponse) => r.id == republicId,
            )?.name;
            this.addressChanges.emit(this.addressName);
            this.loadProvinces(republicId);
          }
        }),
      )
      .subscribe();

    this.formGroup
      .get('provinceId')!
      .valueChanges.pipe(
        takeUntil(this.#formGroupDestroy$),
        takeUntilDestroyed(this.destroyRef),
        tap((provinceId) => {
          this.formGroup.get('communityId')!.reset();
          this.communities = [];

          if (provinceId) {
            this.addressName.province = this.provinces.find(
              (p: ProvinceResponse) => p.id == provinceId,
            )?.name;
            this.addressChanges.emit(this.addressName);
            this.loadCommunities(provinceId);
          }
        }),
      )
      .subscribe();

    this.formGroup
      .get('communityId')!
      .valueChanges.pipe(
        takeUntil(this.#formGroupDestroy$),
        takeUntilDestroyed(this.destroyRef),
        tap((communityId) => {
          if (communityId) {
            this.addressName.community = this.communities.find(
              (p: CommunityResponse) => p.id == communityId,
            )?.name;
            this.addressChanges.emit(this.addressName);
          }
        }),
      )
      .subscribe();
  }
  loadFormAddress() {
    this.formGroup.value.republicId ? this.loadProvinces(this.formGroup.value.republicId) : '';
    this.formGroup.value.provinceId ? this.loadCommunities(this.formGroup.value.provinceId) : '';
  }

  loadRepublics() {
    this.#requestDestroy$.next();
    this.#address
      .getRepublics(this.currentLanguage, this.republicFilter, 1, 10000000)
      .pipe(
        takeUntil(this.#requestDestroy$),
        takeUntilDestroyed(this.destroyRef),
        tap((republics) => {
          this.republics = republics.items;
          const currentRepublicId = this.formGroup.get('republicId')?.value;

          if (this.republicFilter === RepublicFilter.OnlyArtsakh && this.republics.length === 1) {
            const artsakh = this.republics[0];
            this.formGroup.get('republicId')!.patchValue(artsakh.id, { emitEvent: false });
            this.addressName.republic = artsakh.name;
            this.addressChanges.emit(this.addressName);
            this.loadProvinces(artsakh.id);
          } else if (currentRepublicId) {
            this.addressName.republic = this.republics.find(
              (r: RepublicResponse) => r.id == currentRepublicId,
            )?.name;
            this.addressChanges.emit(this.addressName);
          }
        }),
      )
      .subscribe();
  }

  loadProvinces(republicId: any, isTranslationRefresh = false) {
    this.#address
      .getProvincesByRepublic(republicId, this.currentLanguage)
      .pipe(
        takeUntil(this.#requestDestroy$),
        takeUntilDestroyed(this.destroyRef),
        tap((provinces) => {
          if (!this.formGroup.get('republicId')?.value) {
            this.provinces = [];
            return;
          }
          this.provinces = provinces;

          const currentProvinceId = this.formGroup.get('provinceId')?.value;
          if (currentProvinceId) {
            this.addressName.province = this.provinces.find(
              (p: ProvinceResponse) => p.id == currentProvinceId,
            )?.name;
            this.addressChanges.emit(this.addressName);
          }
        }),
      )
      .subscribe();
  }

  loadCommunities(provinceId: any, isTranslationRefresh = false) {
    this.#address
      .getCommunitiesByProvince(provinceId, this.currentLanguage, 1, 100000)
      .pipe(
        takeUntil(this.#requestDestroy$),
        takeUntilDestroyed(this.destroyRef),
        tap((communities) => {
          if (!this.formGroup.get('provinceId')?.value) {
            this.communities = [];
            return;
          }
          this.communities = communities;

          const currentCommunityId = this.formGroup.get('communityId')?.value;
          if (currentCommunityId) {
            this.addressName.community = this.communities.find(
              (p: CommunityResponse) => p.id == currentCommunityId,
            )?.name;
            this.addressChanges.emit(this.addressName);
          }
        }),
      )
      .subscribe();
  }

  clearValue(controlName: string) {
    const control = this.formGroup.get(controlName);
    control?.reset(null);
  }

  showClear(controlName: string): boolean {
    const control = this.formGroup.get(controlName);
    return !!control && control.value != null && control.dirty;
  }

  protected readonly RepublicFilter = RepublicFilter;
}
