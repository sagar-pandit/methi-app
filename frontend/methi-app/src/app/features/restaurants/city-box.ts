import { Component, computed, input, output, signal } from '@angular/core';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { Icon } from '../../shared/icon';
import { contains } from './restaurant-filter';
import { City } from './restaurant.models';

/** Shows the chosen city, and lets the visitor type to find another. */
@Component({
  selector: 'app-city-box',
  imports: [MatAutocompleteModule, Icon],
  templateUrl: './city-box.html',
  styleUrl: './city-box.scss',
})
export class CityBox {
  readonly cities = input.required<City[]>();
  readonly city = input<City>();
  /** The id of the city that the visitor picked from the list. */
  readonly chosen = output<string>();

  protected readonly name = computed(() => this.city()?.name ?? '');
  /** What was typed since the list opened. */
  protected readonly typed = signal('');
  protected readonly matches = computed(() =>
    this.cities().filter((city) => contains(city.name, this.typed())),
  );

  protected nameOf(id: string): string {
    return this.cities().find((city) => city.id === id)?.name ?? '';
  }

  /** The first letter replaces the name in the box, and the next ones follow it. */
  protected selectName(box: HTMLInputElement): void {
    // A list that opens because of a letter can do so before that letter is in "typed".
    if (!this.typed() && box.value === this.name()) {
      box.select();
    }
  }

  /** Puts the chosen city back in the box, whatever was typed. */
  protected reset(box: HTMLInputElement): void {
    this.typed.set('');
    box.value = this.name();
  }
}
