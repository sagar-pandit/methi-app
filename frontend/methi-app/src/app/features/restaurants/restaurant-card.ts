import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { photoOf } from './cuisine-photos';
import { RestaurantSummary } from './restaurant.models';

/** One restaurant in the list, with a picture of its cuisine. */
@Component({
  selector: 'app-restaurant-card',
  imports: [RouterLink],
  template: `
    <a class="card-link" [routerLink]="['/restaurants', restaurant().id]">
      <img [src]="photo()" width="480" height="360" alt="" loading="lazy" />
      <span class="name">{{ restaurant().name }}</span>
      <span class="muted">{{ restaurant().cuisine }}</span>
      <span [class]="restaurant().isOpen ? 'open' : 'closed'">{{
        restaurant().isOpen ? 'Open now' : 'Closed'
      }}</span>
    </a>
  `,
  styleUrl: './restaurant-card.scss',
})
export class RestaurantCard {
  readonly restaurant = input.required<RestaurantSummary>();
  protected readonly photo = computed(() => photoOf(this.restaurant().cuisine));
}
