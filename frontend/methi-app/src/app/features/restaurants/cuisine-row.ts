import { Component, ElementRef, input, output, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { photoOf } from './cuisine-photos';
import { isSame } from './restaurant-filter';

/** Round pictures of cuisines. Choosing the chosen one again takes the choice back. */
@Component({
  selector: 'app-cuisine-row',
  imports: [MatButtonModule, MatIconModule],
  templateUrl: './cuisine-row.html',
  styleUrl: './cuisine-row.scss',
})
export class CuisineRow {
  readonly cuisines = input.required<string[]>();
  readonly chosen = input('');
  /** The cuisine that was chosen, or nothing when the choice was taken back. */
  readonly choose = output<string>();

  private readonly row = viewChild.required<ElementRef<HTMLElement>>('row');
  protected readonly photoOf = photoOf;
  protected readonly isSame = isSame;

  protected scroll(direction: 1 | -1): void {
    const row = this.row().nativeElement;
    row.scrollBy({ left: direction * row.clientWidth * 0.8, behavior: 'smooth' });
  }
}
