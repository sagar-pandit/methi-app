import { Location } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideIcons } from '../../shared/icons';
import { RestaurantPage } from './restaurant.models';
import { RestaurantsPage } from './restaurants.page';

const dosaCorner = { id: 'a1', name: 'Dosa Corner', cuisine: 'South Indian', isOpen: true };
const nightOwl = { id: 'b2', name: 'Night Owl Noodles', cuisine: 'Chinese', isOpen: false };
const wokRoad = { id: 'c3', name: 'Wok Road', cuisine: 'Chinese', isOpen: true };
const chennai = { id: 'c1', name: 'Chennai' };
const pune = { id: 'c2', name: 'Pune' };
const CITIES = '/api/v1/cities';
const RESTAURANTS = '/api/v2/restaurants';
const REMEMBERED = 'methi.cityId';

function listing(items = [dosaCorner, nightOwl, wokRoad], totalCount = items.length) {
  return { items, page: 1, pageSize: 50, totalCount } satisfies RestaurantPage;
}

describe('RestaurantsPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '', component: RestaurantsPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideIcons(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  /** Opens an address, with the cities still to be answered. */
  async function open(url: string) {
    harness = await RouterTestingHarness.create(url);
    TestBed.inject(Router).setUpLocationChangeListener();
  }

  async function openWithCities(url: string) {
    await open(url);
    request(CITIES).flush({ items: [chennai, pune] });
    await settle();
  }

  async function show(url: string, response = listing()) {
    await openWithCities(url);
    request(RESTAURANTS).flush(response);
    await settle();
  }

  // An answer or a new address reaches the page a moment later, and may lead to the next request.
  async function settle() {
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  const request = (url: string) => http.expectOne((r) => r.url === url);
  const element = () => harness.routeNativeElement!;
  const url = () => TestBed.inject(Router).url;
  const heading = () => element().querySelector('h2[tabindex]')!;
  const summary = () => element().querySelector('p[role="status"]')!.textContent;
  const names = () => texts('app-restaurant-card .name');
  const cuisines = () => texts('app-cuisine-row li');

  function texts(selector: string) {
    return Array.from(element().querySelectorAll(selector)).map((node) => node.textContent?.trim());
  }

  function control(label: string) {
    const controls = Array.from(document.querySelectorAll<HTMLElement>('button, a'));
    return controls.find((candidate) => candidate.textContent?.trim() === label)!;
  }

  async function press(label: string) {
    control(label).click();
    await settle();
  }

  async function back() {
    TestBed.inject(Location).back();
    await settle();
  }

  describe('without a city', () => {
    it('asks for one, with every pictured cuisine and no restaurants', async () => {
      await openWithCities('/');

      expect(heading().textContent).toBe('Choose your city');
      expect(summary()).toBe('Choose a city to see its restaurants.');
      expect(texts('.cities button')).toEqual(['Chennai', 'Pune']);
      expect(cuisines()).toHaveLength(14);
      expect(element().querySelector('.breadcrumb')).toBeNull();
      expect((control('Open now') as HTMLButtonElement).disabled).toBe(true);
      http.expectNone((r) => r.url === RESTAURANTS);
    });

    it('applies a cuisine that was chosen first, and keeps the place of the keyboard', async () => {
      await openWithCities('/');

      await press('Chinese');
      expect(url()).toBe('/?cuisine=Chinese');
      expect(document.activeElement).toBe(heading());

      control('Pune').focus();
      await press('Pune');
      expect(url()).toBe('/?cityId=c2&cuisine=Chinese');
      expect(document.activeElement).toBe(heading());
      request(RESTAURANTS).flush(listing());
      await settle();
      expect(names()).toEqual(['Night Owl Noodles', 'Wok Road']);
    });

    it('says when the city in the address is not served', async () => {
      await openWithCities('/?cityId=nonsense');

      expect(summary()).toBe('City not found. Choose another city.');
      expect(texts('.cities button')).toEqual(['Chennai', 'Pune']);
      http.expectNone((r) => r.url === RESTAURANTS);
    });
  });

  describe('keeping the city', () => {
    const remembered = () => localStorage.getItem(REMEMBERED);

    it('remembers a served city from the address, over the one before', async () => {
      localStorage.setItem(REMEMBERED, chennai.id);

      await openWithCities('/?cityId=c2');

      expect(remembered()).toBe(pune.id);
    });

    it('keeps the remembered city when the one in the address is not served', async () => {
      localStorage.setItem(REMEMBERED, chennai.id);

      await openWithCities('/?cityId=nonsense');

      expect(remembered()).toBe(chennai.id);
    });

    it('completes an address without a city, dropping an old page number', async () => {
      localStorage.setItem(REMEMBERED, pune.id);

      await openWithCities('/?page=2&cuisine=Chinese');

      expect(url()).toBe('/?cuisine=Chinese&cityId=c2');
    });

    it('forgets a city that is no longer served, and asks', async () => {
      localStorage.setItem(REMEMBERED, 'closed');

      await openWithCities('/');

      expect(remembered()).toBeNull();
      expect(heading().textContent).toBe('Choose your city');
    });

    it('forgets nothing when the cities cannot be loaded', async () => {
      localStorage.setItem(REMEMBERED, pune.id);

      await open('/');
      request(CITIES).flush('broken', { status: 500, statusText: 'Server Error' });
      await settle();

      expect(remembered()).toBe(pune.id);
    });
  });

  describe('the restaurants of a city', () => {
    it('asks once for as many as the API gives, ignoring a page number', async () => {
      await openWithCities('/?cityId=c2&page=7');

      const { params } = request(RESTAURANTS).request;
      expect(params.keys()).toEqual(['cityId', 'pageSize']);
      expect(params.get('cityId')).toBe(pune.id);
      expect(params.get('pageSize')).toBe('50');
    });

    it('shows each with its picture, cuisine and status, linked to its menu', async () => {
      await show('/?cityId=c2');

      const [first, second] = Array.from(element().querySelectorAll('app-restaurant-card a'));
      expect(first.textContent).toContain('Dosa Corner');
      expect(first.textContent).toContain('South Indian');
      expect(first.textContent).toContain('Open now');
      expect(first.getAttribute('href')).toBe('/restaurants/a1');
      expect(first.querySelector('img')?.getAttribute('src')).toBe('/cuisines/south-indian.webp');
      expect(second.textContent).toContain('Closed');
    });

    it('names the city, its cuisines and the number of restaurants', async () => {
      await show('/?cityId=c2');

      expect(heading().textContent).toBe('Restaurants in Pune');
      expect(cuisines()).toEqual(['Chinese', 'South Indian']);
      expect(summary()).toBe('3 restaurants in Pune');
      expect(texts('.breadcrumb li')).toEqual(['Home', 'India', 'Pune Restaurants']);
      expect(texts('.breadcrumb a')).toEqual(['Home']);
    });

    it('counts one restaurant as one', async () => {
      await show('/?cityId=c2', listing([dosaCorner]));

      expect(summary()).toBe('1 restaurant in Pune');
    });

    it('says when a city has none', async () => {
      await show('/?cityId=c2', listing([]));

      expect(summary()).toBe('There are no restaurants in Pune yet. Choose another city.');
      expect(element().querySelector('app-cuisine-row')).toBeNull();
      expect(control('Clear filters')).toBeUndefined();
    });

    it.each([
      [50, false],
      [51, true],
    ])('of %i restaurants, says that some are missing: %s', async (total, isShown) => {
      const items = Array.from({ length: 50 }, (_, i) => ({ ...dosaCorner, id: `${i}` }));
      await show('/?cityId=c2', listing(items, total));

      expect(!!element().querySelector('.notice')).toBe(isShown);
    });
  });

  describe('narrowing down', () => {
    it.each([
      ['q=owl', ['Night Owl Noodles'], '1 restaurant matches in Pune'],
      ['cuisine=chinese', ['Night Owl Noodles', 'Wok Road'], '2 restaurants match in Pune'],
      ['open=1', ['Dosa Corner', 'Wok Road'], '2 restaurants match in Pune'],
      ['open=yes', ['Dosa Corner', 'Night Owl Noodles', 'Wok Road'], '3 restaurants in Pune'],
      ['open=1&cuisine=Chinese&q=wok', ['Wok Road'], '1 restaurant matches in Pune'],
    ])('follows the address %s', async (params, expected, said) => {
      await show(`/?cityId=c2&${params}`);

      expect(names()).toEqual(expected);
      expect(summary()).toBe(said);
    });

    it('chooses a cuisine by its picture, and takes the choice back', async () => {
      await show('/?cityId=c2');

      await press('Chinese');
      expect(url()).toBe('/?cityId=c2&cuisine=Chinese');
      expect(control('Chinese').getAttribute('aria-pressed')).toBe('true');
      expect(element().textContent).toContain('Cuisine: Chinese');

      await press('Chinese');
      expect(url()).toBe('/?cityId=c2');
    });

    it('chooses a cuisine from the menu', async () => {
      await show('/?cityId=c2');

      element().querySelector<HTMLElement>('.filters button:last-of-type')!.click();
      await settle();
      const items = Array.from(document.querySelectorAll<HTMLElement>('[role="menuitemradio"]'));
      expect(items.map((item) => item.textContent?.trim())).toEqual([
        'All cuisines',
        'Chinese',
        'South Indian',
      ]);
      expect(items[0].getAttribute('aria-checked')).toBe('true');
      items[2].click();
      await settle();

      expect(url()).toBe('/?cityId=c2&cuisine=South%20Indian');
    });

    it('turns "Open now" on and off', async () => {
      await show('/?cityId=c2');

      await press('Open now');
      expect(url()).toBe('/?cityId=c2&open=1');
      await press('Open now');
      expect(url()).toBe('/?cityId=c2');
    });

    it('clears everything at once when nothing matches', async () => {
      await show('/?cityId=c2&q=zzz&cuisine=Chinese&open=1');
      expect(summary()).toBe('No restaurants match in Pune.');
      expect(cuisines()).toEqual(['Chinese', 'South Indian']);

      await press('Clear filters');

      expect(url()).toBe('/?cityId=c2');
      expect(document.activeElement).toBe(heading());
    });
  });

  describe('the modes', () => {
    it.each(['', '&mode=nonsense'])('shows Delivery for "%s"', async (mode) => {
      await show(`/?cityId=c2${mode}`);

      const active = element().querySelector('[role="tab"][aria-selected="true"]')!;
      expect(active.textContent?.trim()).toBe('Delivery');
      expect(names()).toHaveLength(3);
    });

    it.each([
      ['Dining Out', 'dining-out'],
      ['Nightlife', 'nightlife'],
    ])('says that %s is coming soon, and nothing else', async (name, mode) => {
      await show('/?cityId=c2&q=wok');

      await press(name);

      expect(url()).toBe(`/?cityId=c2&q=wok&mode=${mode}`);
      expect(heading().textContent).toBe(name);
      expect(summary()).toBe(`${name} is coming soon.`);
      expect(names()).toEqual([]);
      expect(element().querySelector('app-cuisine-row, .filters')).toBeNull();
    });

    it('goes back to the same list, without asking for it again', async () => {
      await show('/?cityId=c2&q=wok');
      await press('Nightlife');

      await press('Back to Delivery');

      expect(url()).toBe('/?cityId=c2&q=wok');
      expect(names()).toEqual(['Wok Road']);
      expect(document.activeElement).toBe(heading());
      http.expectNone((r) => r.url === RESTAURANTS);
    });

    it('is a step that Back undoes, unlike a filter', async () => {
      await show('/?cityId=c2');
      await press('Open now');
      await press('Nightlife');

      await back();

      expect(url()).toBe('/?cityId=c2&open=1');
    });

    it('goes home to the same city without filters or mode', async () => {
      await show('/?cityId=c2&q=wok&open=1&mode=nightlife');

      await press('Home');

      expect(url()).toBe('/?cityId=c2');
    });
  });

  describe('loading', () => {
    const status = () => element().querySelector('app-request-status')!.textContent;

    it('says so, with nothing else to hear', async () => {
      await open('/?cityId=c2');

      expect(status()).toContain('Loading');
      expect(summary()).toBe('');
    });

    it('offers to try again when the cities cannot be loaded', async () => {
      await open('/?cityId=c2');
      request(CITIES).flush('broken', { status: 500, statusText: 'Server Error' });
      await settle();
      expect(status()).toContain('Something went wrong');
      expect(summary()).toBe('');

      await press('Try again');
      request(CITIES).flush({ items: [pune] });
      await settle();

      request(RESTAURANTS);
      expect(status()).not.toContain('Something went wrong');
    });

    it('offers to try again when the restaurants cannot be loaded, keeping the cities', async () => {
      await openWithCities('/?cityId=c2');
      request(RESTAURANTS).flush('broken', { status: 500, statusText: 'Server Error' });
      await settle();
      expect(status()).toContain('Something went wrong');
      expect(summary()).toBe('');

      await press('Try again');
      http.expectNone(CITIES);
      request(RESTAURANTS).flush(listing());
      await settle();

      expect(names()).toHaveLength(3);
    });

    it('tries again by itself after too many requests', async () => {
      await openWithCities('/?cityId=c2');
      vi.useFakeTimers();
      request(RESTAURANTS).flush('slow down', {
        status: 429,
        statusText: 'Too Many Requests',
        headers: { 'Retry-After': '5' },
      });
      await vi.advanceTimersByTimeAsync(0);
      TestBed.tick();
      expect(status()).toContain('try again by itself in 5 seconds');

      await vi.advanceTimersByTimeAsync(5_000);
      TestBed.tick();
      request(RESTAURANTS).flush(listing());
      await vi.advanceTimersByTimeAsync(0);
      TestBed.tick();

      expect(names()).toHaveLength(3);
      vi.useRealTimers();
    });
  });
});
