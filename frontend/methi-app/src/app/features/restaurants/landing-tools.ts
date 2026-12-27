import { Component, ElementRef, effect, inject, signal, viewChild } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { Cities } from './cities';
import { CityBox } from './city-box';
import { LandingAddress, tidy } from './landing-address';

/** One box in the header: the city, and what to look for in it. */
@Component({
  selector: 'app-landing-tools',
  imports: [CityBox, MatIconModule],
  templateUrl: './landing-tools.html',
  styleUrl: './landing-tools.scss',
})
export class LandingTools {
  protected readonly cities = inject(Cities);
  private readonly address = inject(LandingAddress);
  private readonly box = viewChild.required<ElementRef<HTMLInputElement>>('box');
  /** Searches that have not reached the address yet. */
  private readonly pending = signal(0);

  constructor() {
    effect(() => {
      const box = this.box().nativeElement;
      const text = this.address.text();
      // The address lags behind quick typing, and has no spaces at the ends.
      if (!this.pending() && tidy(box.value) !== text) {
        box.value = text;
      }
    });
  }

  protected async search(text: string): Promise<void> {
    this.pending.update((count) => count + 1);
    await this.address.search(text);
    this.pending.update((count) => count - 1);
  }
}
