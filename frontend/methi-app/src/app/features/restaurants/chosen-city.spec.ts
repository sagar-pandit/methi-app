import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ChosenCity } from './chosen-city';

describe('ChosenCity', () => {
  beforeEach(() => localStorage.clear());

  it('knows nothing before a city is chosen', () => {
    expect(TestBed.inject(ChosenCity).read()).toBeUndefined();
  });

  it('remembers the last city until it is forgotten', () => {
    const city = TestBed.inject(ChosenCity);

    city.remember('pune');
    city.remember('chennai');
    expect(city.read()).toBe('chennai');

    city.forget();
    expect(city.read()).toBeUndefined();
  });

  it('works without remembering when the browser refuses', () => {
    const refusing = {
      defaultView: {
        get localStorage(): Storage {
          throw new Error('Refused');
        },
      },
    };
    TestBed.overrideProvider(DOCUMENT, { useValue: refusing });
    const city = TestBed.inject(ChosenCity);

    expect(() => city.remember('pune')).not.toThrow();
    expect(() => city.forget()).not.toThrow();
    expect(city.read()).toBeUndefined();
  });
});
