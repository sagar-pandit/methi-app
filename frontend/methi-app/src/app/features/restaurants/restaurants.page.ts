import { httpResource } from '@angular/common/http';
import { Component, ElementRef, computed, effect, inject, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatMenuModule } from '@angular/material/menu';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink } from '@angular/router';
import { RequestStatus } from '../../shared/request-status/request-status';
import { retryOnce } from '../../shared/request-status/retry-once';
import { Icon } from '../../shared/icon';
import { ChosenCity } from './chosen-city';
import { Cities } from './cities';
import { cuisinesWithPhoto } from './cuisine-photos';
import { CuisineRow } from './cuisine-row';
import { LandingAddress, Mode } from './landing-address';
import { RestaurantCard } from './restaurant-card';
import { filterRestaurants, isSame } from './restaurant-filter';
import { RestaurantPage } from './restaurant.models';

const modes: { mode: Mode; name: string }[] = [
  { mode: 'dining-out', name: 'Dining Out' },
  { mode: 'delivery', name: 'Delivery' },
  { mode: 'nightlife', name: 'Nightlife' },
];

/** The home page. What it shows is in the address, which the box in the header changes too. */
@Component({
  selector: 'app-restaurants-page',
  imports: [
    CuisineRow,
    MatButtonModule,
    Icon,
    MatMenuModule,
    MatTabsModule,
    RequestStatus,
    RestaurantCard,
    RouterLink,
  ],
  templateUrl: './restaurants.page.html',
  styleUrl: './restaurants.page.scss',
})
export class RestaurantsPage {
  protected readonly address = inject(LandingAddress);
  protected readonly cities = inject(Cities);
  private readonly remembered = inject(ChosenCity);
  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  protected readonly modes = modes;
  protected readonly isSame = isSame;
  protected readonly city = this.cities.chosen;
  /** The mode that Methi does not have yet, if one is chosen. */
  protected readonly comingSoon = computed(() =>
    this.address.mode() === 'delivery'
      ? undefined
      : modes.find(({ mode }) => mode === this.address.mode()),
  );
  protected readonly needsCity = computed(() => this.cities.list.hasValue() && !this.city());

  // 50 is the most that the API gives at once.
  protected readonly restaurants = httpResource<RestaurantPage>(() => {
    const city = this.city();
    return city && { url: '/api/v2/restaurants', params: { cityId: city.id, pageSize: 50 } };
  });
  private readonly all = computed(() =>
    this.restaurants.hasValue() ? this.restaurants.value().items : [],
  );
  protected readonly matches = computed(() =>
    filterRestaurants(this.all(), {
      text: this.address.text(),
      cuisine: this.address.cuisine(),
      openNow: this.address.openNow(),
    }),
  );
  /** The cuisines of the city, or every one with a picture before a city is chosen. */
  protected readonly cuisines = computed(() =>
    this.needsCity()
      ? cuisinesWithPhoto
      : [...new Set(this.all().map(({ cuisine }) => cuisine))].sort((a, b) => a.localeCompare(b)),
  );

  private readonly retryCitiesIn = retryOnce(this.cities.list);
  private readonly retryRestaurantsIn = retryOnce(this.restaurants);
  protected readonly retryIn = computed(() => this.retryCitiesIn() ?? this.retryRestaurantsIn());

  protected readonly title = computed(() => {
    const city = this.city();
    return (
      this.comingSoon()?.name ??
      (city && `Restaurants in ${city.name}`) ??
      (this.needsCity() ? 'Choose your city' : 'Restaurants')
    );
  });

  /** What the page found, or what the visitor can do. Empty while the request status speaks. */
  protected readonly summary = computed(() => {
    const comingSoon = this.comingSoon();
    if (comingSoon) {
      return `${comingSoon.name} is coming soon.`;
    }
    if (this.needsCity()) {
      return this.address.cityId()
        ? 'City not found. Choose another city.'
        : 'Choose a city to see its restaurants.';
    }
    return this.restaurants.hasValue() ? this.count(this.restaurants.value().totalCount) : '';
  });

  constructor() {
    effect(() => {
      const city = this.city();
      if (city) {
        this.remembered.remember(city.id);
      } else if (this.needsCity() && !this.address.cityId()) {
        this.returnToRememberedCity();
      }
    });
  }

  protected chooseCity(id: string): void {
    this.cities.choose(id);
    this.focusHeading();
  }

  protected chooseCuisine(cuisine: string): void {
    this.address.chooseCuisine(cuisine);
    if (this.needsCity() && cuisine) {
      this.focusHeading();
    }
  }

  protected clearFilters(): void {
    this.address.clearFilters();
    this.focusHeading();
  }

  // For controls that go away when they are used, which would lose the keyboard's place.
  protected focusHeading(): void {
    this.heading().nativeElement.focus();
  }

  protected tryAgain(): void {
    if (this.cities.list.error()) {
      this.cities.list.reload();
    } else {
      this.restaurants.reload();
    }
  }

  private count(total: number): string {
    const city = this.city()?.name;
    if (total === 0) {
      return `There are no restaurants in ${city} yet. Choose another city.`;
    }
    if (!this.address.isFiltered()) {
      return `${total} ${total === 1 ? 'restaurant' : 'restaurants'} in ${city}`;
    }
    const found = this.matches().length;
    if (found === 0) {
      return `No restaurants match in ${city}.`;
    }
    return found === 1
      ? `1 restaurant matches in ${city}`
      : `${found} restaurants match in ${city}`;
  }

  private returnToRememberedCity(): void {
    const city = this.cities.find(this.remembered.read());
    if (city) {
      this.address.addCity(city.id);
    } else {
      this.remembered.forget();
    }
  }
}
