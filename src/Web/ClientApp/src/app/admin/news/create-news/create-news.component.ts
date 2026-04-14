import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Editor, NgxEditorModule, Toolbar } from 'ngx-editor';
import { ActivatedRoute, Router } from '@angular/router';
import { NewsService } from '../news.service';
import { MatError, MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatOption, MatSelect } from '@angular/material/select';
import { MatInput } from '@angular/material/input';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatTab, MatTabGroup } from '@angular/material/tabs';
import { MatButton, MatIconButton, MatMiniFabButton } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { Language, NewsState, NewsStatus } from '../../../web-api-client';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { LanguageSupportService } from '../../../core/services/language-support.service';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { FileMetadataService } from '../../../core/services/file-metadata.service';
import { PageLoaderComponent } from '../../../shared/page-loader/page-loader.component';
import {
  catchError,
  delay,
  EMPTY,
  finalize,
  from,
  mergeMap,
  Observable,
  of,
  switchMap,
  tap,
  toArray,
} from 'rxjs';
import { SnackbarService } from 'src/app/core/services/snackbar.service';
import { WhiteSpaceValidatorService } from 'src/app/core/services/white-space-validator.service';
import { map } from 'rxjs/operators';

@Component({
  selector: 'app-create-news',
  standalone: true,
  imports: [
    MatFormField,
    MatSelect,
    ReactiveFormsModule,
    MatOption,
    MatInput,
    MatDatepickerModule,
    MatIconModule,
    NgxEditorModule,
    MatError,
    MatTabGroup,
    MatTab,
    MatButton,
    MatMiniFabButton,
    MatLabel,
    MatIconButton,
    TranslateModule,
    MatProgressSpinnerModule,
    MatSuffix,
    PageLoaderComponent,
  ],
  templateUrl: './create-news.component.html',
  styleUrl: './create-news.component.scss',
})
export class CreateNewsComponent implements OnInit, OnDestroy {
  #snackBar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #whiteSpace = inject(WhiteSpaceValidatorService);
  #fileMetadataService = inject(FileMetadataService);

  newsForm!: FormGroup;
  stateOptions = [
    { value: NewsState.Draft, label: 'news.states.Draft' },
    { value: NewsState.Confirmed, label: 'news.states.Confirmed' },
    { value: NewsState.Published, label: 'news.states.Published' },
  ];
  statusOptions = [
    { value: NewsStatus.Unregistered, label: 'news.statuses.Unregistered' },
    { value: NewsStatus.Registered, label: 'news.statuses.Registered' },
    { value: NewsStatus.Approved, label: 'news.statuses.Approved' },
  ];

  // URLs for existing items to preview
  existingMainImagePreview = signal<string | null>(null);
  existingAdditionalImagesPreview = signal<{ id: string; url: string }[]>([]);
  existingPdfsPreview = signal<{ id: string; url: string; name: string }[]>([]);

  mainImagePreview = signal<string | null>(null); // URL of uploaded main image (or local if just selected? no, let's keep separate)
  additionalImagesPreview = signal<{ id: string; url: string }[]>([]);
  pdfPreviews = signal<{ id: string; name: string }[]>([]);

  // Selected but not uploaded files
  selectedMainFile = signal<File | null>(null);
  selectedAdditionalFiles = signal<{ file: File; url: string }[]>([]);
  selectedPdfFiles = signal<{ file: File; name: string }[]>([]);

  languages = [
    { id: Language.Hy, name: 'languages.Hy' },
    { id: Language.Ru, name: 'languages.Ru' },
    { id: Language.En, name: 'languages.En' },
  ];

  isEditMode = signal(false);
  editId = signal<string | null>(null);
  isLoading = signal(false);
  isUploading = signal(false);

  editors: { [key: number]: Editor } = {};
  toolbar: Toolbar = [
    ['bold', 'italic'],
    ['underline', 'strike'],
    ['code', 'blockquote'],
    ['ordered_list', 'bullet_list'],
    [{ heading: ['h1', 'h2', 'h3', 'h4', 'h5', 'h6'] }],
    ['link', 'image'],
    ['text_color', 'background_color'],
    ['align_left', 'align_center', 'align_right', 'align_justify'],
  ];

  constructor(
    private fb: FormBuilder,
    private router: Router,
    private route: ActivatedRoute,
    private newsService: NewsService,
    private langSupport: LanguageSupportService,
  ) {}

  get translations(): any {
    return this.newsForm.get('translations');
  }

  ngOnInit(): void {
    this.languages.forEach((lang) => {
      this.editors[lang.id] = new Editor();
    });

    this.#initForm();

    this.route.paramMap.subscribe((params) => {
      const id = params.get('id');
      if (id) {
        this.isEditMode.set(true);
        this.editId.set(id);
        this.loadAndPatchData(id);
      }
    });
  }

  #isHtmlEmpty(html: string): boolean {
    if (!html) return true;
    const text = html
      .replace(/<[^>]*>?/gm, '')
      .replace(/&nbsp;/g, '')
      .trim();
    return text.length === 0;
  }

  translationsValidator(control: AbstractControl): ValidationErrors | null {
    const titleGroup = control.get('title');
    const descGroup = control.get('description');
    if (!titleGroup || !descGroup) return null;

    let hasComplete = false;
    let errors: any = {};

    [Language.Hy, Language.Ru, Language.En].forEach((lang) => {
      const tCtrl = titleGroup.get(lang.toString());
      const dCtrl = descGroup.get(lang.toString());

      const tVal = tCtrl?.value?.trim() || '';
      const dVal = dCtrl?.value || '';
      const dEmpty = this.#isHtmlEmpty(dVal);
      const tEmpty = !tVal;

      if (!tEmpty && !dEmpty) {
        hasComplete = true;
      } else if (!tEmpty && dEmpty) {
        errors['missingDescription_' + lang] = true;
      } else if (tEmpty && !dEmpty) {
        errors['missingTitle_' + lang] = true;
      }
    });

    if (!hasComplete) {
      errors.translationRequired = true;
    }

    return Object.keys(errors).length > 0 ? errors : null;
  }

  loadAndPatchData(id: string): void {
    this.isLoading.set(true);
    this.newsService
      .getById(id)
      .pipe(
        tap((item) => {
          this.newsForm.patchValue({
            publishDate: item.publishDate ? new Date(item.publishDate) : new Date(),
            status: item.status,
            mainImageId: item.mainImage?.id,
            additionalImageIds: item.additionalImages?.map((x) => x.id) || [],
            pdfIds: item.pdfs?.map((x) => x.id) || [],
          });

          if (item.translations) {
            const translationsArray = this.newsForm.get('translations') as any;
            item.translations.forEach((t) => {
              const group = translationsArray.controls.find(
                (c: any) => c.get('language')?.value === t.language,
              );
              if (group) {
                group.patchValue({
                  title: t.title,
                  description: t.description,
                });
              }
            });
          }

          if (item.mainImage) {
            this.existingMainImagePreview.set(item.mainImage.copyPath);
          }
          this.existingAdditionalImagesPreview.set(
            item.additionalImages?.map((img) => ({ id: img.id, url: img.copyPath })) || [],
          );
          this.existingPdfsPreview.set(
            item.pdfs?.map((pdf) => ({ id: pdf.id, url: pdf.copyPath, name: pdf.filename })) || [],
          );
        }),
        switchMap((data) => {
          if (this.isLoading()) {
            return of(data).pipe(
              delay(1000),
              tap(() => this.isLoading.set(false)),
            );
          }
          return of(data);
        }),
        catchError(() => {
          this.isLoading.set(false);
          this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
          return of(null);
        }),
      )
      .subscribe();
  }

  onMainImageChange(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;

    if (!['image/png', 'image/jpeg', 'image/jpg'].includes(file.type)) {
      this.#snackBar.error(this.#translate.instant('news.errors.invalidFileType'));
      return;
    }

    if (file.size > 5 * 1024 * 1024) {
      this.#snackBar.error(this.#translate.instant('news.errors.fileSizeExceeded'));
      return;
    }

    this.selectedMainFile.set(file);
    this.mainImagePreview.set(URL.createObjectURL(file));

    (event.target as HTMLInputElement).value = '';
  }

  uploadMainImage(): void {
    const file = this.selectedMainFile();
    if (!file) return;

    this.isUploading.set(true);
    this.#fileMetadataService
      .upload(file)
      .pipe(
        tap((id) => {
          this.newsForm.patchValue({ mainImageId: id });
          this.selectedMainFile.set(null);
          this.existingMainImagePreview.set(null);
          this.#snackBar.success(this.#translate.instant('messages.actionSucceeded'));
        }),
        catchError(() => {
          this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
          return of(null);
        }),
        finalize(() => this.isUploading.set(false)),
      )
      .subscribe();
  }

  removeMainImage(): void {
    this.mainImagePreview.set(null);
    this.existingMainImagePreview.set(null);
    this.selectedMainFile.set(null);
    this.newsForm.patchValue({ mainImageId: null });
  }

  async onAdditionalImagesChange(event: Event): Promise<void> {
    const fileInput = event.target as HTMLInputElement;
    const files = Array.from(fileInput.files || []);
    if (!files.length) return;

    const totalImagesCount =
      (this.newsForm.value.additionalImageIds?.length || 0) +
      this.selectedAdditionalFiles().length +
      files.length;

    if (totalImagesCount > 10) {
      this.#snackBar.error(this.#translate.instant('news.errors.maxImagesExceeded'));
      fileInput.value = '';
      return;
    }

    for (const file of files) {
      if (!['image/png', 'image/jpeg', 'image/jpg'].includes(file.type)) {
        this.#snackBar.error(this.#translate.instant('news.errors.someFilesInvalidType'));
        continue;
      }
      if (file.size > 5 * 1024 * 1024) {
        this.#snackBar.error(this.#translate.instant('news.errors.someFilesSizeExceeded'));
        continue;
      }

      this.selectedAdditionalFiles.update((prev) => [
        ...prev,
        { file, url: URL.createObjectURL(file) },
      ]);
    }
    fileInput.value = '';
  }

  uploadAdditionalImages(): void {
    const selected = this.selectedAdditionalFiles();
    if (!selected.length) return;

    this.isUploading.set(true);

    from(selected)
      .pipe(
        mergeMap(
          (item) =>
            this.#fileMetadataService.upload(item.file).pipe(
              map((id) => ({ id, url: item.url })),
              catchError(() => {
                this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
                return EMPTY;
              }),
            ),
          3,
        ),
        toArray(),
        finalize(() => this.isUploading.set(false)),
      )
      .subscribe((results) => {
        const currentIds = this.newsForm.value.additionalImageIds || [];

        this.newsForm.patchValue({
          additionalImageIds: [...currentIds, ...results.map((r) => r.id)],
        });

        this.additionalImagesPreview.update((prev) => [...prev, ...results]);
        this.selectedAdditionalFiles.set([]);

        this.#snackBar.success(this.#translate.instant('messages.actionSucceeded'));
      });
  }

  removeAdditionalImage(id: string): void {
    const currentIds = (this.newsForm.value.additionalImageIds as string[]).filter((x) => x !== id);
    this.newsForm.patchValue({ additionalImageIds: currentIds });
    this.additionalImagesPreview.update((prev) => prev.filter((x) => x.id !== id));
    this.existingAdditionalImagesPreview.update((prev) => prev.filter((x) => x.id !== id));
  }

  removeSelectedAdditionalImage(index: number): void {
    this.selectedAdditionalFiles.update((selected) => {
      const newSelected = [...selected];
      newSelected.splice(index, 1);
      return newSelected;
    });
  }

  async onPdfsChange(event: Event): Promise<void> {
    const fileInput = event.target as HTMLInputElement;
    const files = Array.from(fileInput.files || []);
    if (!files.length) return;

    const totalPdfsCount =
      (this.newsForm.value.pdfIds?.length || 0) + this.selectedPdfFiles().length + files.length;

    if (totalPdfsCount > 10) {
      this.#snackBar.error(this.#translate.instant('news.errors.maxPdfsExceeded'));
      fileInput.value = '';
      return;
    }

    for (const file of files) {
      if (file.type !== 'application/pdf') {
        this.#snackBar.error(this.#translate.instant('news.errors.someFilesNotPdf'));
        continue;
      }
      if (file.size > 5 * 1024 * 1024) {
        this.#snackBar.error(this.#translate.instant('news.errors.someFilesSizeExceeded'));
        continue;
      }
      this.selectedPdfFiles.update((prev) => [...prev, { file, name: file.name }]);
    }
    fileInput.value = '';
  }

  uploadPdfs(): void {
    const selected = this.selectedPdfFiles();
    if (!selected.length) return;

    this.isUploading.set(true);

    from(selected)
      .pipe(
        mergeMap(
          (item) =>
            this.#fileMetadataService.upload(item.file).pipe(
              map((id) => ({ id, name: item.name })),
              catchError(() => {
                this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
                return EMPTY;
              }),
            ),
          3,
        ),
        toArray(),
        finalize(() => this.isUploading.set(false)),
      )
      .subscribe((results) => {
        const currentIds = this.newsForm.value.pdfIds || [];

        this.newsForm.patchValue({
          pdfIds: [...currentIds, ...results.map((r) => r.id)],
        });

        this.pdfPreviews.update((prev) => [...prev, ...results]);
        this.selectedPdfFiles.set([]);

        this.#snackBar.success(this.#translate.instant('messages.actionSucceeded'));
      });
  }

  removePdf(id: string): void {
    const currentIds = (this.newsForm.value.pdfIds as string[]).filter((x) => x !== id);
    this.newsForm.patchValue({ pdfIds: currentIds });
    this.pdfPreviews.update((prev) => prev.filter((x) => x.id !== id));
    this.existingPdfsPreview.update((prev) => prev.filter((x) => x.id !== id));
  }

  removeSelectedPdf(index: number): void {
    this.selectedPdfFiles.update((selected) => {
      const newSelected = [...selected];
      newSelected.splice(index, 1);
      return newSelected;
    });
  }

  async onSubmit(): Promise<void> {
    if (this.newsForm.invalid) {
      this.newsForm.markAllAsTouched();
      return;
    }
    this.isLoading.set(true);
    const formValue = this.newsForm.value;

    const commandPayload: any = {
      translations: formValue.translations,
      publishDate:
        formValue.publishDate instanceof Date
          ? formValue.publishDate
          : new Date(formValue.publishDate),
      status: formValue.status,
      mainImageId: formValue.mainImageId,
      additionalImageIds: formValue.additionalImageIds,
      pdfIds: formValue.pdfIds,
    };

    const editIdValue = this.editId();
    const request$: Observable<any> =
      this.isEditMode() && editIdValue
        ? this.newsService.update({ ...commandPayload, id: editIdValue })
        : this.newsService.create(commandPayload);

    request$
      .pipe(
        tap(() => {
          this.router.navigate(['/admin/news']);
          this.#snackBar.success(this.#translate.instant('messages.actionSucceeded'));
        }),
        catchError(() => {
          this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
          return of(null);
        }),
        finalize(() => this.isLoading.set(false)),
      )
      .subscribe();
  }

  #createTranslationsGroup(lang: Language): FormGroup {
    return this.fb.group({
      title: [
        '',
        [Validators.required, Validators.maxLength(100), this.#whiteSpace.noWhitespaceValidator],
      ],
      description: [
        '',
        [
          Validators.required,
          this.#whiteSpace.requiredValidatorForEditor,
          this.#whiteSpace.noWhitespaceValidatorForEditor,
        ],
      ],
      language: [lang],
    });
  }

  #initForm() {
    this.newsForm = this.fb.group(
      {
        publishDate: [new Date(), Validators.required],
        status: [NewsStatus.Unregistered],
        mainImageId: [null, Validators.required],
        additionalImageIds: [[]],
        pdfIds: [[]],
        translations: this.fb.array(
          Object.values(Language)
            .filter((value) => typeof value === 'number')
            .map((lang) => this.#createTranslationsGroup(lang as Language)),
        ),
      },
      { validators: this.translationsValidator.bind(this) },
    );
  }

  ngOnDestroy(): void {
    Object.values(this.editors).forEach((editor) => editor.destroy());
  }
}
