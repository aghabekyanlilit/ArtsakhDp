import { Component, OnDestroy, OnInit, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Editor, NgxEditorModule, Toolbar } from 'ngx-editor';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  MatError,
  MatFormField,
  MatHint,
  MatLabel,
} from '@angular/material/form-field';
import { MatOption, MatSelect } from '@angular/material/select';
import { MatInput } from '@angular/material/input';
import {
  MatDatepicker,
  MatDatepickerInput,
  MatDatepickerToggle,
} from '@angular/material/datepicker';
import { MatTab, MatTabGroup } from '@angular/material/tabs';
import {
  MatAnchor,
  MatButton,
  MatMiniFabButton,
} from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { Language } from '../../../web-api-client';

@Component({
  selector: 'app-create-news',
  standalone: true,
  imports: [
    MatFormField,
    MatSelect,
    ReactiveFormsModule,
    MatOption,
    MatInput,
    MatDatepickerInput,
    MatDatepickerToggle,
    MatDatepicker,
    NgxEditorModule,
    MatError,
    MatTabGroup,
    RouterLink,
    MatAnchor,
    MatTab,
    MatButton,
    MatIcon,
    MatMiniFabButton,
    MatLabel,
    MatHint,
  ],
  templateUrl: './create-news.component.html',
  styleUrl: './create-news.component.scss',
})
export class CreateNewsComponent implements OnInit, OnDestroy {
  newsForm!: FormGroup;
  stateOptions = Object.values(NewsState);
  statusOptions = Object.values(NewsStatus);

  languages = [
    { id: Language.Hy, name: 'Armenian (Hy)' },
    { id: Language.Ru, name: 'Russian (Ru)' },
    { id: Language.En, name: 'English (En)' },
  ];

  isEditMode = signal(false);
  editId = signal<string | null>(null);

  mainImageError = signal('');
  additionalImagesError = signal('');
  pdfsError = signal('');

  editors: Record<number, Editor> = {};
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
  ) { }

  ngOnInit(): void {
    this.editors = {
      [Language.Hy]: new Editor(),
      [Language.Ru]: new Editor(),
      [Language.En]: new Editor(),
    };

    this.newsForm = this.fb.group(
      {
        title: this.fb.group({
          [Language.Hy]: [''],
          [Language.Ru]: [''],
          [Language.En]: [''],
        }),
        description: this.fb.group({
          [Language.Hy]: [''],
          [Language.Ru]: [''],
          [Language.En]: [''],
        }),
        publishDate: [new Date(), Validators.required],
        state: [NewsState.Draft, Validators.required],
        status: [NewsStatus.Unregistered, Validators.required],
        mainImage: [null, Validators.required],
        additionalImages: [[]],
        pdfs: [[]],
      },
      { validators: this.translationsValidator.bind(this) },
    );

    this.route.paramMap.subscribe((params) => {
      const id = params.get('id');
      if (id) {
        this.isEditMode.set(true);
        this.editId.set(id);
        this.loadAndPatchData(id);
      }
    });
  }

  ngOnDestroy(): void {
    Object.values(this.editors).forEach((editor) => editor.destroy());
  }

  private isHtmlEmpty(html: string): boolean {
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
      const dEmpty = this.isHtmlEmpty(dVal);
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
    const saved = localStorage.getItem('newsList');
    if (saved) {
      const list: News[] = JSON.parse(saved);
      const item = list.find((n) => n.id === id);
      if (item) {
        let titlePatch = {
          [Language.Hy]: '',
          [Language.Ru]: '',
          [Language.En]: '',
        };
        let descPatch = {
          [Language.Hy]: '',
          [Language.Ru]: '',
          [Language.En]: '',
        };

        if (Array.isArray(item.translations)) {
          item.translations.forEach((t) => {
            titlePatch[t.language as unknown as keyof typeof titlePatch] =
              t.title;
            descPatch[t.language as unknown as keyof typeof descPatch] =
              t.description;
          });
        }

        this.newsForm.patchValue({
          title: titlePatch,
          description: descPatch,
          publishDate: item.publishDate
            ? new Date(item.publishDate)
            : new Date(),
          state: item.state,
          status: item.status,
          mainImage: item.mainImage,
          additionalImages: item.additionalImages || [],
          pdfs: item.pdfs || [],
        });
      }
    }
  }

  onMainImageChange(event: Event): void {
    this.mainImageError.set('');
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) {
      this.newsForm.patchValue({ mainImage: null });
      return;
    }

    if (!['image/png', 'image/jpeg', 'image/jpg'].includes(file.type)) {
      this.mainImageError.set(
        'Invalid file type. Only PNG, JPG, JPEG allowed.',
      );
      return;
    }

    if (file.size > 5 * 1024 * 1024) {
      this.mainImageError.set('File size exceeds 5MB.');
      return;
    }

    this.convertToBase64(file).then((base64) => {
      this.newsForm.patchValue({ mainImage: base64 });
      this.newsForm.get('mainImage')?.updateValueAndValidity();
    });

    (event.target as HTMLInputElement).value = '';
  }

  removeMainImage(): void {
    this.newsForm.patchValue({ mainImage: null });
    this.newsForm.get('mainImage')?.updateValueAndValidity();
  }

  async onAdditionalImagesChange(event: Event): Promise<void> {
    this.additionalImagesError.set('');
    const fileInput = event.target as HTMLInputElement;
    const files = Array.from(fileInput.files || []);
    if (!files.length) return;

    const currentImages = this.newsForm.value.additionalImages || [];
    if (currentImages.length + files.length > 10) {
      this.additionalImagesError.set('Maximum 10 images total allowed.');
      return;
    }

    const validBase64s: string[] = [];
    for (const file of files) {
      if (!['image/png', 'image/jpeg', 'image/jpg'].includes(file.type)) {
        this.additionalImagesError.set('Some files have invalid type.');
        continue;
      }
      if (file.size > 5 * 1024 * 1024) {
        this.additionalImagesError.set('Some files exceed 5MB.');
        continue;
      }
      validBase64s.push(await this.convertToBase64(file));
    }

    this.newsForm.patchValue({
      additionalImages: [...currentImages, ...validBase64s],
    });
    fileInput.value = '';
  }

  removeAdditionalImage(index: number): void {
    const images = [...(this.newsForm.value.additionalImages || [])];
    if (index > -1 && index < images.length) {
      images.splice(index, 1);
      this.newsForm.patchValue({ additionalImages: images });
    }
  }

  async onPdfsChange(event: Event): Promise<void> {
    this.pdfsError.set('');
    const fileInput = event.target as HTMLInputElement;
    const files = Array.from(fileInput.files || []);
    if (!files.length) return;

    const currentPdfs = this.newsForm.value.pdfs || [];
    if (currentPdfs.length + files.length > 10) {
      this.pdfsError.set('Maximum 10 PDFs total allowed.');
      return;
    }

    const validPdfs: { name: string; data: string }[] = [];
    for (const file of files) {
      if (file.type !== 'application/pdf') {
        this.pdfsError.set('Some files are not PDF.');
        continue;
      }
      if (file.size > 10 * 1024 * 1024) {
        this.pdfsError.set('Some files exceed 10MB.');
        continue;
      }
      const data = await this.convertToBase64(file);
      validPdfs.push({ name: file.name, data });
    }

    this.newsForm.patchValue({
      pdfs: [...currentPdfs, ...validPdfs],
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

  private convertToBase64(file: File): Promise<string> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.readAsDataURL(file);
      reader.onload = () => resolve(reader.result as string);
      reader.onerror = (error) => reject(error);
    });
  }

  onSubmit(): void {
    console.log(this.newsForm);

    if (this.newsForm.invalid) {
      this.newsForm.markAllAsTouched();

      // Log invalid controls
      const invalidControls: { [key: string]: string[] } = {};
      Object.keys(this.newsForm.controls).forEach(key => {
        const control = this.newsForm.get(key);
        if (control?.invalid) {
          if (control instanceof FormGroup) {
            Object.keys(control.controls).forEach(subKey => {
              const subControl = control.get(subKey);
              if (subControl?.invalid) {
                invalidControls[`${key}.${subKey}`] = Object.keys(subControl.errors || {});
              }
            });
          } else {
            invalidControls[key] = Object.keys(control.errors || {});
          }
        }
      });
      if (this.newsForm.errors) {
        invalidControls['Form'] = Object.keys(this.newsForm.errors);
      }
      console.log('Invalid Controls:', invalidControls);
      return;
    }

    const formValue = this.newsForm.value;

    // Formatting publish date
    let publishDate = formValue.publishDate;
    if (publishDate instanceof Date) {
      publishDate = publishDate.toISOString();
    }

    // Creating command payload structure
    const translationsPayload = [
      {
        language: Language.Hy,
        title: formValue.title[Language.Hy],
        description: formValue.description[Language.Hy],
      },
      {
        language: Language.Ru,
        title: formValue.title[Language.Ru],
        description: formValue.description[Language.Ru],
      },
      {
        language: Language.En,
        title: formValue.title[Language.En],
        description: formValue.description[Language.En],
      },
    ].filter(
      (t) =>
        t.title && (t.description ? !this.isHtmlEmpty(t.description) : false),
    );

    const commandPayload: News = {
      id:
        this.isEditMode() && this.editId()
          ? this.editId()!
          : Date.now().toString(),
      translations: translationsPayload,
      publishDate: publishDate,
      state: formValue.state,
      status: formValue.status,
      mainImage: formValue.mainImage,
      additionalImages: formValue.additionalImages,
      pdfs: formValue.pdfs,
    };

    console.log('Command Formatted Data:', commandPayload);

    const saved = localStorage.getItem('newsList');
    let list: News[] = saved ? JSON.parse(saved) : [];

    const editIdValue = this.editId();
    if (this.isEditMode() && editIdValue) {
      const index = list.findIndex((n) => n.id === editIdValue);
      if (index > -1) {
        list[index] = commandPayload;
      }
    } else {
      list.push(commandPayload);
    }

    localStorage.setItem('newsList', JSON.stringify(list));
    this.router.navigate(['/news']);
  }
}

export enum NewsState {
  Draft = 'Draft',
  Confirmed = 'Confirmed',
  Published = 'Published',
}

export enum NewsStatus {
  Unregistered = 'Unregistered',
  Registered = 'Registered',
  Approved = 'Approved',
}

export interface LocalizedContent {
  language: Language;
  title: string;
  description: string;
}

export interface News {
  id: string; // for local storage tracking
  translations: LocalizedContent[];
  publishDate: Date | string;
  state: NewsState;
  status: NewsStatus;
  mainImage: string | null; // base64
  additionalImages: string[]; // base64
  pdfs: { name: string; data: string }[]; // base64
}
