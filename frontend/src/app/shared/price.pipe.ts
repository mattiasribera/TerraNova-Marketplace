import { Pipe, PipeTransform } from '@angular/core';

const FORMAT = new Intl.NumberFormat('es-BO', { maximumFractionDigits: 0 });

/** "$ 185.000" for sales, "$ 1.200 /mes" for rentals. */
@Pipe({ name: 'price' })
export class PricePipe implements PipeTransform {
  transform(value: number, operation?: string): string {
    const amount = `$ ${FORMAT.format(value)}`;
    return operation === 'Alquiler' ? `${amount} /mes` : amount;
  }
}
