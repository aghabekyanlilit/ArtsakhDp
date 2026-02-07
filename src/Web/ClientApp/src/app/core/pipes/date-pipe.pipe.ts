import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'datePipe',
  standalone: true
})
export class DatePipePipe implements PipeTransform {
  transform(value: Date | string): string {
    const date = new Date(value);
    const today = new Date();

    const isToday = date.toDateString() === today.toDateString();

    return isToday
      ? new Intl.DateTimeFormat('en', { hour: '2-digit', minute: '2-digit' }).format(date)
      : new Intl.DateTimeFormat('en', { day: '2-digit', month: '2-digit', year: 'numeric' }).format(date);
  }
}
