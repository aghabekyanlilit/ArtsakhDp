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
import { MatError, MatFormField, MatHint, MatLabel, MatSuffix } from '@angular/material/form-field';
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
import { finalize, of } from 'rxjs';
import { catchError, tap } from 'rxjs/operators';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { WhiteSpaceValidatorService } from '../../../core/services/white-space-validator.service';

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
  ],
  templateUrl: './create-news.component.html',
  styleUrl: './create-news.component.scss',
})
export class CreateNewsComponent implements OnInit, OnDestroy {
  #snackBar = inject(SnackbarService);
  #translate = inject(TranslateService);
  #whiteSpace = inject(WhiteSpaceValidatorService);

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

  mainImagePreview = signal<string | null>(null);
  additionalImagesPreview = signal<{ file: File; url: string }[]>([]);

  languages = [
    { id: Language.Hy, name: 'languages.Hy' },
    { id: Language.Ru, name: 'languages.Ru' },
    { id: Language.En, name: 'languages.En' },
  ];

  isEditMode = signal(false);
  editId = signal<string | null>(null);
  isLoading = signal(false);

  mainImageError = signal('');
  additionalImagesError = signal('');
  pdfsError = signal('');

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
      } else if (tEmpty && dEmpty) {
        // Option: if they didn't touch anything in this lang, it might be fine
        // UNLESS it's the only language. The original code only cared if ONE was complete.
      }
    });

    // If description is now required for ALL languages (because of Validators.required),
    // then the group validator just needs to ensure at least one is "hasComplete".
    // Actually, if we use Validators.required on individual controls, they will all independently fail.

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
          // 1. Patch basic fields
          this.newsForm.patchValue({
            publishDate: item.publishDate ? new Date(item.publishDate) : new Date(),
            status: item.status,
            mainImage: item.mainImage,
            additionalImages: [],
            pdfs: [],
          });

          // 2. Patch Translations (Stable approach)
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

          // 3. Set Preview Signals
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
        finalize(() => this.isLoading.set(false)),
        catchError(() => {
          this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
          return of(null);
        }),
      )
      .subscribe();
  }
  onMainImageChange(event: Event): void {
    this.mainImageError.set('');
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) {
      this.newsForm.patchValue({ mainImage: null });
      return;
    }

    if (!['image/png', 'image/jpeg', 'image/jpg'].includes(file.type)) {
      this.mainImageError.set(this.langSupport.getTranslation('news.errors.invalidFileType'));
      return;
    }

    if (file.size > 5 * 1024 * 1024) {
      this.mainImageError.set(this.langSupport.getTranslation('news.errors.fileSizeExceeded'));
      return;
    }

    this.newsForm.patchValue({ mainImage: file });
    this.newsForm.get('mainImage')?.updateValueAndValidity();

    if (this.mainImagePreview()) {
      URL.revokeObjectURL(this.mainImagePreview()!);
    }
    this.mainImagePreview.set(URL.createObjectURL(file));

    // Reset existing image preview if user selects a new one
    this.existingMainImagePreview.set(null);

    (event.target as HTMLInputElement).value = '';
  }

  removeMainImage(): void {
    if (this.mainImagePreview()) {
      URL.revokeObjectURL(this.mainImagePreview()!);
      this.mainImagePreview.set(null);
    }
    this.existingMainImagePreview.set(null);
    this.newsForm.patchValue({ mainImage: null });
    this.newsForm.get('mainImage')?.updateValueAndValidity();
  }

  async onAdditionalImagesChange(event: Event): Promise<void> {
    this.additionalImagesError.set('');
    const fileInput = event.target as HTMLInputElement;
    const files = Array.from(fileInput.files || []);
    if (!files.length) return;

    const totalImagesProposed =
      this.existingAdditionalImagesPreview().length +
      this.additionalImagesPreview().length +
      files.length;

    if (totalImagesProposed > 10) {
      this.additionalImagesError.set(this.langSupport.getTranslation('news.errors.maxImagesExceeded'));
      fileInput.value = '';
      return;
    }

    const validFiles: { file: File; url: string }[] = [];
    for (const file of files) {
      if (!['image/png', 'image/jpeg', 'image/jpg'].includes(file.type)) {
        this.additionalImagesError.set(
          this.langSupport.getTranslation('news.errors.someFilesInvalidType'),
        );
        continue;
      }
      if (file.size > 5 * 1024 * 1024) {
        this.additionalImagesError.set(
          this.langSupport.getTranslation('news.errors.someFilesSizeExceeded'),
        );
        continue;
      }
      validFiles.push({ file, url: URL.createObjectURL(file) });
    }

    const newPreviewList = [...this.additionalImagesPreview(), ...validFiles];
    this.additionalImagesPreview.set(newPreviewList);

    this.newsForm.patchValue({
      additionalImages: newPreviewList.map((p) => p.file),
    });
    fileInput.value = '';
  }

  removeAdditionalImage(index: number): void {
    const images = [...this.additionalImagesPreview()];
    if (index > -1 && index < images.length) {
      URL.revokeObjectURL(images[index].url);
      images.splice(index, 1);
      this.additionalImagesPreview.set(images);
      this.newsForm.patchValue({ additionalImages: images.map((p) => p.file) });
    }
  }

  removeExistingAdditionalImage(index: number): void {
    const images = [...this.existingAdditionalImagesPreview()];
    if (index > -1 && index < images.length) {
      images.splice(index, 1);
      this.existingAdditionalImagesPreview.set(images);
    }
  }

  async onPdfsChange(event: Event): Promise<void> {
    this.pdfsError.set('');
    const fileInput = event.target as HTMLInputElement;
    const files = Array.from(fileInput.files || []);
    if (!files.length) return;

    const validFiles: File[] = [];
    for (const file of files) {
      if (file.type !== 'application/pdf') {
        this.pdfsError.set(this.langSupport.getTranslation('news.errors.someFilesNotPdf'));
        continue;
      }
      validFiles.push(file);
    }

    // Get current NEW files already in the form (ignore existing ones from DB)
    const currentNewPdfs = (this.newsForm.get('pdfs')?.value || []).filter(
      (f: any) => f instanceof File,
    );

    const totalPdfsProposed =
      this.existingPdfsPreview().length + currentNewPdfs.length + validFiles.length;

    if (totalPdfsProposed > 10) {
      this.pdfsError.set(this.langSupport.getTranslation('news.errors.maxPdfsExceeded'));
      fileInput.value = '';
      return;
    }

    // Update form with ONLY the new files
    this.newsForm.patchValue({
      pdfs: [...currentNewPdfs, ...validFiles],
    });

    fileInput.value = '';
  }
  removePdf(index: number): void {
    const pdfs = [...(this.newsForm.value.pdfs || [])];
    if (index > -1 && index < pdfs.length) {
      pdfs.splice(index, 1);
      this.newsForm.patchValue({ pdfs });
    }
  }

  removeExistingPdf(index: number): void {
    const pdfs = [...this.existingPdfsPreview()];
    if (index > -1 && index < pdfs.length) {
      pdfs.splice(index, 1);
      this.existingPdfsPreview.set(pdfs);
    }
  }

  // Add this helper to your CreateNewsComponent class
  private async urlToBlob(
    url: string,
    fileName: string,
  ): Promise<{ data: Blob; fileName: string }> {
    const response = await fetch(url);
    const blob = await response.blob();
    return { data: blob, fileName: fileName };
  }

  async onSubmit(): Promise<void> {
    if (this.newsForm.invalid) {
      this.newsForm.markAllAsTouched();
      return;
    }
    this.isLoading.set(true);
    const formValue = this.newsForm.value;

    // --- COLLECT ALL ADDITIONAL IMAGES (Existing + New) ---
    const allAdditionalImages: { data: Blob; fileName: string }[] = [];

    const totalAdditionalImages =
      this.existingAdditionalImagesPreview().length + this.additionalImagesPreview().length;

    if (totalAdditionalImages > 10) {
      this.#snackBar.error(this.langSupport.getTranslation('news.errors.maxImagesExceeded'));
      this.isLoading.set(false);
      return;
    }

    // 1. Convert Existing to Blobs
    for (const img of this.existingAdditionalImagesPreview()) {
      const blobData = await this.urlToBlob(img.url, `existing_${img.id}.jpg`);
      allAdditionalImages.push(blobData);
    }
    // 2. Add New Files
    this.additionalImagesPreview().forEach((p) => {
      allAdditionalImages.push({ data: p.file, fileName: p.file.name });
    });

    // --- COLLECT ALL PDFs (Existing + New) ---
    const allPdfs: { data: Blob; fileName: string }[] = [];

    const newPdfs = (formValue.pdfs as any[])?.filter((f) => f instanceof File) || [];
    const totalPdfs = this.existingPdfsPreview().length + newPdfs.length;

    if (totalPdfs > 10) {
      this.#snackBar.error(this.langSupport.getTranslation('news.errors.maxPdfsExceeded'));
      this.isLoading.set(false);
      return;
    }

    // 1. Convert Existing to Blobs
    for (const pdf of this.existingPdfsPreview()) {
      const blobData = await this.urlToBlob(pdf.url, pdf.name);
      allPdfs.push(blobData);
    }
    // 2. Add New Files
    newPdfs.forEach((file: File) => {
      allPdfs.push({ data: file, fileName: file.name });
    });

    // --- MAIN IMAGE ---
    let mainImgPayload = undefined;
    if (formValue.mainImage instanceof File) {
      mainImgPayload = { data: formValue.mainImage, fileName: formValue.mainImage.name };
    } else if (this.existingMainImagePreview()) {
      mainImgPayload = await this.urlToBlob(this.existingMainImagePreview()!, 'main_image.jpg');
    }

    const commandPayload: any = {
      translations: formValue.translations,
      publishDate:
        formValue.publishDate instanceof Date
          ? formValue.publishDate
          : new Date(formValue.publishDate),
      status: formValue.status,
      mainImage: mainImgPayload,
      additionalImages: allAdditionalImages,
      pdfs: allPdfs,
    };

    const editIdValue = this.editId();
    if (this.isEditMode() && editIdValue) {
      this.newsService
        .update({ ...commandPayload, id: editIdValue })
        .pipe(
          tap(() => {
            this.router.navigate(['/admin/news']);
            this.#snackBar.success(this.#translate.instant('messages.actionSucceeded'));
          }),
          catchError(() => {
            this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
            return of(null);
          }),
          finalize(() => {
            this.isLoading.set(false);
          }),
        )
        .subscribe();
    } else {
      this.newsService
        .create(commandPayload)
        .pipe(
          tap(() => {
            this.router.navigate(['/admin/news']);
            this.#snackBar.success(this.#translate.instant('messages.actionSucceeded'));
          }),
          catchError(() => {
            this.#snackBar.error(this.#translate.instant('messages.actionFailed'));
            return of(null);
          }),
          finalize(() => {
            this.isLoading.set(false);
          }),
        )
        .subscribe();
    }
  }

  #createTranslationsGroup(lang: Language): FormGroup {
    return this.fb.group({
      title: ['', [Validators.required, this.#whiteSpace.noWhitespaceValidator]],
      description: ['', [Validators.required, this.#whiteSpace.requiredValidatorForEditor, this.#whiteSpace.noWhitespaceValidatorForEditor]],
      language: [lang],
    });
  }

  #initForm() {
    this.newsForm = this.fb.group(
      {
        publishDate: [new Date(), Validators.required],
        status: [NewsStatus.Unregistered, Validators.required],
        mainImage: [null, Validators.required],
        additionalImages: [[]],
        pdfs: [[]],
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
