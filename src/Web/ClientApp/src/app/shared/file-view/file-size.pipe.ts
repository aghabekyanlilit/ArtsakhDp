import { Pipe, PipeTransform } from '@angular/core';

type unit = 'bytes' | 'k' | 'm' | 'g';
type unitPrecisionMap = {
  [u in unit]: number;
};

const defaultPrecisionMap: unitPrecisionMap = {
  bytes: 0,
  k: 0,
  m: 1,
  g: 1,
};

@Pipe({
  standalone: true,
  name: 'fileSize'
})
export class FileSizePipe implements PipeTransform {

  private readonly units: unit[] = ['bytes', 'k', 'm', 'g'];

  transform(bytes: number = 0, precision: number | unitPrecisionMap = defaultPrecisionMap): string {

    if (isNaN(parseFloat(String(bytes))) || !isFinite(bytes)) return '?';

    let unitIndex = 0;

    while (bytes >= 1024) {
      bytes /= 1024;
      unitIndex++;
    }

    const _unit = this.units[unitIndex];


    if (typeof precision === 'number') {
      return `${bytes.toFixed(+precision)}${_unit}`;
    }
    return `${bytes.toFixed(precision[_unit])}${_unit}`;
  }

}
