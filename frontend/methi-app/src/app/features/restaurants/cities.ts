import { httpResource } from '@angular/common/http';
import { Injectable, computed, inject } from '@angular/core';
import { LandingAddress } from './landing-address';
import { City } from './restaurant.models';

/** The cities that Methi serves, loaded once for the header and the page together. */
@Injectable({ providedIn: 'root' })
export class Cities {
  private readonly address = inject(LandingAddress);

  readonly list = httpResource<{ items: City[] }>(() => '/api/v1/cities');
  readonly all = computed(() => (this.list.hasValue() ? this.list.value().items : []));
  /** The city in the address, once it turns out to be one that Methi serves. */
  readonly chosen = computed(() => this.find(this.address.cityId()));

  find(id: string | undefined): City | undefined {
    return this.all().find((city) => city.id === id);
  }

  choose(id: string): void {
    if (id === this.chosen()?.id) {
      this.address.showDelivery();
    } else {
      // Another city may not have the same cuisines. Before the first city, a cuisine was asked for.
      this.address.showCity(id, this.chosen() ? '' : this.address.cuisine());
    }
  }
}
