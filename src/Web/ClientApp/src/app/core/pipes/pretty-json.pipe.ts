import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'prettyJson',
  standalone: true
})
export class PrettyJsonPipe implements PipeTransform {

  transform(value: string): string {
    try {
      return JSON.stringify(JSON.parse(value), null, 6);
    } catch {
      return JSON.stringify(value, null, 2);
    }
  }

}
