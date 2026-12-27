import { httpResource } from '@angular/common/http';
import { Component, ElementRef, computed, effect, inject, input, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatInputModule } from '@angular/material/input';
import { MatListModule } from '@angular/material/list';
import { Router, RouterLink } from '@angular/router';
import { RequestStatus } from '../../shared/request-status/request-status';
import { retryOnce } from '../../shared/request-status/retry-once';
import { ChosenCity } from './chosen-city';
import { City, RestaurantPage } from './restaurant.models';

@Component({
  selector: 'app-restaurants-page',
  imports: [MatButtonModule, MatInputModule, MatListModule, RequestStatus, RouterLink],
  templateUrl: './restaurants.page.html',
  styleUrl: './restaurants.page.scss',
})
export class RestaurantsPage {
  /** The city and page number from the address, such as `/restaurants?cityId=…&page=2`. */
  readonly cityId = input<string>();
  readonly page = input<string>();

  private readonly router = inject(Router);
  private readonly chosenCity = inject(ChosenCity);
  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  protected readonly cities = httpResource<{ items: City[] }>(() => '/api/v1/cities');
  /** The city in the address, once it turns out to be one that Methi serves. */
  protected readonly city = computed(() => this.find(this.cityId()));
  protected readonly restaurants = httpResource<RestaurantPage>(() => {
    const city = this.city();
    return (
      city && {
        url: '/api/v2/restaurants',
        params: { cityId: city.id, page: this.page() ?? '1' },
      }
    );
  });

  private readonly retryCitiesIn = retryOnce(this.cities);
  private readonly retryRestaurantsIn = retryOnce(this.restaurants);
  protected readonly retryIn = computed(() => this.retryCitiesIn() ?? this.retryRestaurantsIn());

  /** What the page found, or what the visitor can do about finding nothing. */
  protected readonly summary = computed(() => {
    const city = this.city();
    if (city) {
      return this.restaurants.hasValue()
        ? countOf(this.restaurants.value().totalCount, city.name)
        : '';
    }
    if (!this.cities.hasValue()) {
      return '';
    }
    return this.cityId()
      ? 'City not found. Choose another city.'
      : 'Choose a city to see its restaurants.';
  });

  constructor() {
    effect(() => {
      const city = this.city();
      if (city) {
        this.chosenCity.remember(city.id);
      } else if (this.cities.hasValue() && !this.cityId()) {
        this.returnToRememberedCity();
      }
    });
  }

  protected pageCount(result: RestaurantPage): number {
    return Math.ceil(result.totalCount / result.pageSize);
  }

  protected choose(cityId: string): void {
    void this.router.navigate(['/restaurants'], { queryParams: { cityId } });
  }

  protected goTo(page: number): void {
    // The buttons go away while the next page loads, which would lose the keyboard's place.
    this.heading().nativeElement.focus();
    const queryParams = { cityId: this.cityId(), page: page > 1 ? page : undefined };
    void this.router.navigate(['/restaurants'], { queryParams });
  }

  protected tryAgain(): void {
    if (this.cities.error()) {
      this.cities.reload();
    } else {
      this.restaurants.reload();
    }
  }

  // Replaces the address, so that Back does not lead to one that moves on at once.
  private returnToRememberedCity(): void {
    const city = this.find(this.chosenCity.read());
    if (city) {
      const queryParams = { cityId: city.id };
      void this.router.navigate(['/restaurants'], { queryParams, replaceUrl: true });
    } else {
      this.chosenCity.forget();
    }
  }

  private find(id: string | undefined): City | undefined {
    return this.cities.hasValue()
      ? this.cities.value().items.find((city) => city.id === id)
      : undefined;
  }
}

function countOf(count: number, city: string): string {
  if (count === 0) {
    return `There are no restaurants in ${city} yet. Choose another city.`;
  }
  return `${count} ${count === 1 ? 'restaurant' : 'restaurants'} in ${city}`;
}
