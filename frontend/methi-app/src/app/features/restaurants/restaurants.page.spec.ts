import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { City, RestaurantPage } from './restaurant.models';
import { RestaurantsPage } from './restaurants.page';

const dosaCorner = { id: 'a1', name: 'Dosa Corner', cuisine: 'South Indian', isOpen: true };
const nightOwl = { id: 'b2', name: 'Night Owl Noodles', cuisine: 'Chinese', isOpen: false };
const chennai = { id: 'c1', name: 'Chennai' };
const pune = { id: 'c2', name: 'Pune' };
const CITIES = '/api/v1/cities';
const RESTAURANTS = '/api/v2/restaurants';
const REMEMBERED = 'methi.cityId';

function listing(changes: Partial<RestaurantPage> = {}): RestaurantPage {
  return { items: [dosaCorner, nightOwl], page: 1, pageSize: 20, totalCount: 50, ...changes };
}

describe('RestaurantsPage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<RestaurantsPage>;
  let element: HTMLElement;
  let navigate: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  });

  /** Opens the page at an address, with the cities still to be answered. */
  function open(cityId?: string, page?: string) {
    fixture = TestBed.createComponent(RestaurantsPage);
    fixture.componentRef.setInput('cityId', cityId);
    fixture.componentRef.setInput('page', page);
    element = fixture.nativeElement as HTMLElement;
    TestBed.tick();
    return request(CITIES);
  }

  async function openWithCities(cityId?: string, page?: string, items: City[] = [chennai, pune]) {
    open(cityId, page).flush({ items });
    await settle();
  }

  async function show(response: RestaurantPage, page?: string) {
    await openWithCities(pune.id, page);
    request(RESTAURANTS).flush(response);
    await settle();
  }

  // An answer reaches the page a moment later, and may lead to the next request.
  async function settle() {
    await Promise.resolve();
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();
  }

  const request = (url: string) => http.expectOne((r) => r.url === url);
  const heading = () => element.querySelector('h2')!;
  const select = () => element.querySelector('select')!;
  const summary = () => element.querySelector('p[role="status"]')!.textContent;

  function button(label: string) {
    const buttons = Array.from(element.querySelectorAll('button'));
    return buttons.find((candidate) => candidate.textContent?.trim() === label)!;
  }

  describe('choosing a city', () => {
    it('asks for a city and shows no restaurants', async () => {
      await openWithCities();

      expect(summary()).toBe('Choose a city to see its restaurants.');
      expect(heading().textContent).toBe('Restaurants');
      expect(select().selectedOptions[0].textContent).toBe('Choose a city');
      http.expectNone((r) => r.url === RESTAURANTS);
      expect(navigate).not.toHaveBeenCalled();
    });

    it('offers the served cities in their order', async () => {
      await openWithCities();

      const names = Array.from(select().options).map((option) => option.textContent);
      expect(names).toEqual(['Choose a city', 'Chennai', 'Pune']);
    });

    it('puts the chosen city in the address, without a page', async () => {
      await show(listing({ page: 2 }), '2');

      select().value = chennai.id;
      select().dispatchEvent(new Event('change'));

      expect(navigate).toHaveBeenCalledWith(['/restaurants'], {
        queryParams: { cityId: chennai.id },
      });
    });

    it('asks for the restaurants of the city and page in the address', async () => {
      await openWithCities(pune.id, '2');

      const { params } = request(RESTAURANTS).request;
      expect(params.get('cityId')).toBe(pune.id);
      expect(params.get('page')).toBe('2');
    });

    it('follows the address to another city', async () => {
      await show(listing());

      fixture.componentRef.setInput('cityId', chennai.id);
      TestBed.tick();

      expect(request(RESTAURANTS).request.params.get('cityId')).toBe(chennai.id);
      expect(heading().textContent).toBe('Restaurants in Chennai');
      expect(select().value).toBe(chennai.id);
    });

    it('names the city and says how many restaurants it has', async () => {
      await show(listing({ totalCount: 2 }));

      expect(heading().textContent).toBe('Restaurants in Pune');
      expect(select().value).toBe(pune.id);
      expect(summary()).toBe('2 restaurants in Pune');
    });

    it('counts one restaurant as one', async () => {
      await show(listing({ items: [dosaCorner], totalCount: 1 }));

      expect(summary()).toBe('1 restaurant in Pune');
    });

    it('says when a city has no restaurants', async () => {
      await show(listing({ items: [], totalCount: 0 }));

      expect(summary()).toBe('There are no restaurants in Pune yet. Choose another city.');
    });

    it('says when the city in the address is not served', async () => {
      await openWithCities('nonsense');

      expect(summary()).toBe('City not found. Choose another city.');
      expect(select()).not.toBeNull();
      http.expectNone((r) => r.url === RESTAURANTS);
    });

    it('offers to try again when the cities cannot be loaded', async () => {
      open(pune.id).flush('broken', { status: 500, statusText: 'Server Error' });
      await settle();
      expect(element.textContent).toContain('Something went wrong');

      button('Try again').click();
      TestBed.tick();
      request(CITIES).flush({ items: [pune] });
      await settle();

      request(RESTAURANTS);
      expect(element.textContent).not.toContain('Something went wrong');
    });
  });

  describe('keeping the city', () => {
    const remembered = () => localStorage.getItem(REMEMBERED);

    it('remembers a served city from the address, over the one before', async () => {
      localStorage.setItem(REMEMBERED, chennai.id);

      await openWithCities(pune.id);

      expect(remembered()).toBe(pune.id);
      expect(navigate).not.toHaveBeenCalled();
    });

    it('keeps the remembered city when the one in the address is not served', async () => {
      localStorage.setItem(REMEMBERED, chennai.id);

      await openWithCities('nonsense');

      expect(remembered()).toBe(chennai.id);
      expect(navigate).not.toHaveBeenCalled();
    });

    it.each([undefined, '2'])(
      'completes an address without a city, dropping page %s and adding no history',
      async (page) => {
        localStorage.setItem(REMEMBERED, pune.id);

        await openWithCities(undefined, page);

        expect(navigate).toHaveBeenCalledExactlyOnceWith(['/restaurants'], {
          queryParams: { cityId: pune.id },
          replaceUrl: true,
        });
      },
    );

    it('forgets a city that is no longer served, and asks', async () => {
      localStorage.setItem(REMEMBERED, 'closed');

      await openWithCities();

      expect(remembered()).toBeNull();
      expect(summary()).toBe('Choose a city to see its restaurants.');
      expect(navigate).not.toHaveBeenCalled();
    });

    it('forgets nothing when the cities cannot be loaded', async () => {
      localStorage.setItem(REMEMBERED, pune.id);

      open().flush('broken', { status: 500, statusText: 'Server Error' });
      await settle();

      expect(remembered()).toBe(pune.id);
    });
  });

  describe('the list', () => {
    it('says that it is loading', () => {
      open(pune.id);

      expect(element.querySelector('[role="status"]')?.textContent).toContain('Loading');
    });

    it('shows the name, cuisine and status of each restaurant, with a link', async () => {
      await show(listing());

      const links = element.querySelectorAll('mat-nav-list a');
      expect(links[0].textContent).toContain('Dosa Corner');
      expect(links[0].textContent).toContain('South Indian');
      expect(links[0].textContent).toContain('Open now');
      expect(links[0].getAttribute('href')).toBe('/restaurants/a1');
      expect(links[1].textContent).toContain('Closed');
    });

    it('cannot go back from the first page', async () => {
      await show(listing());

      expect(element.textContent).toContain('Page 1 of 3');
      expect(button('Previous').disabled).toBe(true);
      expect(button('Next').disabled).toBe(false);
    });

    it('cannot go past the last page', async () => {
      await show(listing({ page: 3 }), '3');

      expect(button('Previous').disabled).toBe(false);
      expect(button('Next').disabled).toBe(true);
    });

    it.each([
      ['Next', 1, 2],
      ['Previous', 3, 2],
      ['Previous', 2, undefined],
    ])('keeps the city when %s is pressed on page %i', async (label, from, to) => {
      await show(listing({ page: from }), `${from}`);

      button(label).click();

      expect(navigate).toHaveBeenCalledWith(['/restaurants'], {
        queryParams: { cityId: pune.id, page: to },
      });
    });

    it('moves to the heading when the page changes, as the buttons go away', async () => {
      await show(listing());

      button('Next').click();

      expect(document.activeElement).toBe(heading());
    });

    it("offers the city's first page when there is nothing on this one", async () => {
      await show(listing({ items: [], page: 9 }), '9');

      expect(element.textContent).toContain('There are no restaurants on this page.');
      expect(element.querySelector('a')?.getAttribute('href')).toBe('/restaurants?cityId=c2');
    });

    it('shows the list after trying again, without asking for the cities again', async () => {
      await openWithCities(pune.id);
      request(RESTAURANTS).flush('broken', { status: 500, statusText: 'Server Error' });
      await settle();
      expect(element.textContent).toContain('Something went wrong');

      button('Try again').click();
      TestBed.tick();
      http.expectNone(CITIES);
      request(RESTAURANTS).flush(listing());
      await settle();

      expect(element.textContent).toContain('Dosa Corner');
      expect(element.textContent).not.toContain('Something went wrong');
    });

    it('offers all restaurants when the page number is invalid', async () => {
      await openWithCities(pune.id, 'abc');
      request(RESTAURANTS).flush('invalid', { status: 400, statusText: 'Bad Request' });
      await settle();

      expect(element.textContent).toContain('Not found');
      expect(element.querySelector('a')?.getAttribute('href')).toBe('/restaurants');
    });

    it('tries again by itself after too many requests', async () => {
      await openWithCities(pune.id);
      vi.useFakeTimers();
      const wait = { 'Retry-After': '5' };
      request(RESTAURANTS).flush('slow down', {
        status: 429,
        statusText: 'Too Many Requests',
        headers: wait,
      });
      await vi.advanceTimersByTimeAsync(0);
      TestBed.tick();
      expect(element.textContent).toContain('try again by itself in 5 seconds');

      await vi.advanceTimersByTimeAsync(5_000);
      TestBed.tick();
      request(RESTAURANTS).flush(listing());
      await vi.advanceTimersByTimeAsync(0);
      TestBed.tick();

      expect(element.textContent).toContain('Dosa Corner');
      vi.useRealTimers();
    });
  });
});
