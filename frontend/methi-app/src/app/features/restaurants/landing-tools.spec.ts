import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Location } from '@angular/common';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideIcons } from '../../shared/icons';
import { CityBox } from './city-box';
import { LandingTools } from './landing-tools';

@Component({ imports: [LandingTools], template: '<app-landing-tools />' })
class Host {}

describe('LandingTools', () => {
  let harness: RouterTestingHarness;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '', component: Host }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideIcons(),
      ],
    });
  });

  async function open(url: string) {
    harness = await RouterTestingHarness.create(url);
    TestBed.inject(Router).setUpLocationChangeListener();
    const items = [
      { id: 'c1', name: 'Chennai' },
      { id: 'c2', name: 'Pune' },
    ];
    TestBed.inject(HttpTestingController).expectOne('/api/v1/cities').flush({ items });
    await harness.fixture.whenStable();
  }

  const element = () => harness.routeNativeElement!;
  const search = () => element().querySelector<HTMLInputElement>('input[type="search"]')!;
  const url = () => TestBed.inject(Router).url;

  async function type(text: string) {
    search().value = text;
    search().dispatchEvent(new Event('input'));
    await harness.fixture.whenStable();
  }

  async function choose(id: string) {
    const box = harness.fixture.debugElement.query((node) => node.name === 'app-city-box');
    (box.componentInstance as CityBox).chosen.emit(id);
    await harness.fixture.whenStable();
  }

  async function back() {
    TestBed.inject(Location).back();
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();
  }

  it.each(['/', '/?cityId=nonsense'])('cannot search without a city, as at %s', async (address) => {
    await open(address);

    expect(search().disabled).toBe(true);
  });

  it('keeps the cuisine that was asked for before the first city', async () => {
    await open('/?cuisine=Italian&mode=nightlife');
    await choose('c2');

    expect(url()).toBe('/?cityId=c2&cuisine=Italian');
  });

  it('drops the search and filters for another city, and Back returns to them', async () => {
    await open('/?cityId=c2&q=dosa&cuisine=Italian&open=1&mode=nightlife');
    await choose('c1');
    expect(url()).toBe('/?cityId=c1');

    await back();
    expect(url()).toBe('/?cityId=c2&q=dosa&cuisine=Italian&open=1&mode=nightlife');
  });

  it('keeps everything but the mode when the same city is chosen again', async () => {
    await open('/?cityId=c2&q=dosa&mode=nightlife');
    await choose('c2');

    expect(url()).toBe('/?cityId=c2&q=dosa');
  });

  it('searches while typing, leaves the mode, and adds no history', async () => {
    await open('/?cityId=c2');
    await harness.navigateByUrl('/?cityId=c1&open=1&mode=nightlife');
    await type('dos');
    await type('dosa ');

    expect(url()).toBe('/?cityId=c1&open=1&q=dosa');
    expect(search().value).toBe('dosa ');
    await back();
    expect(url()).toBe('/?cityId=c2');
    expect(search().value).toBe('');
  });

  it('removes an empty search from the address', async () => {
    await open('/?cityId=c2&q=dosa');
    expect(search().value).toBe('dosa');

    await type(' ');

    expect(url()).toBe('/?cityId=c2');
  });

  it('searches for 100 characters at most', async () => {
    await open('/?cityId=c2');
    await type('a'.repeat(101));

    expect(url()).toBe(`/?cityId=c2&q=${'a'.repeat(100)}`);
  });
});
