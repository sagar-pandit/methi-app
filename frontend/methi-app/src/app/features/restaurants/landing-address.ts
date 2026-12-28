import { Injectable, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Params, Router } from '@angular/router';

export type Mode = 'delivery' | 'dining-out' | 'nightlife';

const LONGEST_SEARCH = 100;

/**
 * What the address of the landing page holds, such as `/?cityId=…&q=dosa&open=1`, and the ways to
 * change it. The header and the page both use it, and Back restores it.
 */
@Injectable({ providedIn: 'root' })
export class LandingAddress {
  private readonly router = inject(Router);
  private readonly params = toSignal(inject(ActivatedRoute).queryParamMap);

  readonly cityId = computed(() => this.read('cityId'));
  readonly text = computed(() => tidy(this.read('q')));
  readonly cuisine = computed(() => this.read('cuisine'));
  readonly openNow = computed(() => this.read('open') === '1');
  readonly mode = computed<Mode>(() => {
    const mode = this.read('mode');
    return mode === 'dining-out' || mode === 'nightlife' ? mode : 'delivery';
  });
  readonly isFiltered = computed(() => !!this.text() || !!this.cuisine() || this.openNow());

  /** Shows a city without any search or filter, apart from a cuisine that was asked for. */
  showCity(cityId: string, cuisine = ''): void {
    void this.router.navigate(['/'], {
      queryParams: withoutEmpty({ cityId, cuisine }),
    });
  }

  /** Adds the city to an address without one. Back does not lead to an address that moves on at once. */
  addCity(cityId: string): void {
    void this.change({ cityId, page: null });
  }

  showDelivery(): void {
    void this.router.navigate(['/'], {
      queryParams: { mode: null },
      queryParamsHandling: 'merge',
    });
  }

  search(text: string): Promise<boolean> {
    return this.change({ q: tidy(text) || null, mode: null });
  }

  chooseCuisine(cuisine: string): void {
    void this.change({ cuisine: cuisine || null });
  }

  showOpenOnly(openNow: boolean): void {
    void this.change({ open: openNow ? '1' : null });
  }

  clearFilters(): void {
    void this.change({ q: null, cuisine: null, open: null });
  }

  // Replaces the history entry, so that Back does not undo a search letter by letter.
  private change(queryParams: Params): Promise<boolean> {
    return this.router.navigate(['/'], {
      queryParams,
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  private read(name: string): string {
    return this.params()?.get(name) ?? '';
  }
}

/** A search text as the address keeps it. */
export function tidy(text: string): string {
  return text.trim().slice(0, LONGEST_SEARCH);
}

function withoutEmpty(params: Record<string, string>): Params {
  return Object.fromEntries(Object.entries(params).filter(([, value]) => value));
}
