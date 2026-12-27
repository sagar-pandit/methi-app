import { DOCUMENT, Injectable, inject } from '@angular/core';

const KEY = 'methi.cityId';

/**
 * The last city whose restaurants were looked at, kept in this browser. A browser may refuse to keep
 * anything, and then there is just nothing to remember.
 */
@Injectable({ providedIn: 'root' })
export class ChosenCity {
  private readonly window = inject(DOCUMENT).defaultView;

  read(): string | undefined {
    return this.attempt((storage) => storage.getItem(KEY)) ?? undefined;
  }

  remember(cityId: string): void {
    this.attempt((storage) => storage.setItem(KEY, cityId));
  }

  forget(): void {
    this.attempt((storage) => storage.removeItem(KEY));
  }

  // Even asking for the storage can throw.
  private attempt<T>(use: (storage: Storage) => T): T | undefined {
    try {
      return this.window ? use(this.window.localStorage) : undefined;
    } catch {
      return undefined;
    }
  }
}
