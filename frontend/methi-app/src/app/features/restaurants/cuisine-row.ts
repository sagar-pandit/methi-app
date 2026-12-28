import {
  Component,
  ElementRef,
  afterRenderEffect,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Icon } from '../../shared/icon';
import { photoOf } from './cuisine-photos';
import { isSame } from './restaurant-filter';

/** Round pictures of cuisines. Choosing the chosen one again takes the choice back. */
@Component({
  selector: 'app-cuisine-row',
  imports: [MatButtonModule, Icon],
  templateUrl: './cuisine-row.html',
  styleUrl: './cuisine-row.scss',
  host: { '(window:resize)': 'findEnds()' },
})
export class CuisineRow {
  readonly cuisines = input.required<string[]>();
  readonly chosen = input('');
  /** The cuisine that was chosen, or nothing when the choice was taken back. */
  readonly choose = output<string>();

  private readonly row = viewChild.required<ElementRef<HTMLElement>>('row');
  protected readonly hasMoreBefore = signal(false);
  protected readonly hasMoreAfter = signal(false);
  protected readonly photoOf = photoOf;
  protected readonly isSame = isSame;

  constructor() {
    afterRenderEffect(() => {
      this.cuisines();
      this.findEnds();
    });
  }

  /** Each arrow shows only while there is something to move to. */
  protected findEnds(): void {
    const { scrollLeft, clientWidth, scrollWidth } = this.row().nativeElement;
    this.hasMoreBefore.set(scrollLeft > 1);
    this.hasMoreAfter.set(scrollLeft + clientWidth < scrollWidth - 1);
  }

  protected scroll(direction: 1 | -1): void {
    const row = this.row().nativeElement;
    row.scrollBy({ left: direction * row.clientWidth * 0.8, behavior: 'smooth' });
  }
}
