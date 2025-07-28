import {Directive, ElementRef, HostListener, inject} from '@angular/core';

@Directive({
  selector: '[appOnlyNumbersInput]',
  standalone: true
})
export class OnlyNumbersInputDirective {
  private regex: RegExp = new RegExp('^[0-9]*$');
  private specialKeys: string[] = ['Backspace', 'Tab', 'End', 'Home', 'ArrowLeft', 'ArrowRight'];
  private el = inject(ElementRef);

  @HostListener('keydown', ['$event'])
  onKeyDown(event: KeyboardEvent) {
    if (this.specialKeys.includes(event.key)) {
      return;
    }

    const current: string = this.el.nativeElement.value;
    const next: string = current.concat(event.key);

    if (!this.regex.test(next)) {
      event.preventDefault();
    }
  }

}
