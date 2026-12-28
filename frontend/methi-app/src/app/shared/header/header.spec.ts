import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { Router, provideRouter } from '@angular/router';
import { Role, Session } from '../../core/auth/session.models';
import { SessionService } from '../../core/auth/session.service';
import { Cities } from '../../features/restaurants/cities';
import { Header } from './header';

@Component({ template: '' })
class Page {}

describe('Header', () => {
  const current = signal<Session | undefined>(undefined);
  const sessions = {
    session: current,
    load: vi.fn(),
    signOut: vi.fn(),
  };

  const cities = { all: signal([]), chosen: signal(undefined) };

  beforeEach(() => {
    vi.clearAllMocks();
    current.set(undefined);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '**', component: Page }]),
        { provide: Cities, useValue: cities },
        { provide: SessionService, useValue: sessions },
      ],
    });
  });

  async function show(session?: Session) {
    current.set(session);
    const fixture = TestBed.createComponent(Header);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  function actions(element: HTMLElement) {
    const controls = Array.from(element.querySelectorAll<HTMLElement>('nav a, nav button'));
    return controls.map((control) => control.textContent?.trim());
  }

  it('shows the name while the session is loading', async () => {
    const element = await show();

    expect(element.querySelector('img')?.alt).toBe('Methi home');
    expect(actions(element)).toEqual([]);
    expect(sessions.load).toHaveBeenCalled();
  });

  it('links the logo to the home page', async () => {
    const element = await show();
    const home = element.querySelector('a[href="/"]')!;

    expect(home.querySelector('img')?.getAttribute('src')).toBe('/methi/logo.svg');
  });

  it('says that sign-in is unavailable', async () => {
    const element = await show({ isSignedIn: false, isUnavailable: true });

    expect(actions(element)).toEqual([]);
    expect(element.querySelector('nav')?.textContent).toContain('Sign-in unavailable');
  });

  it.each([
    ['log in', 0, 'app-sign-in-dialog'],
    ['sign up', 1, 'app-sign-up-dialog'],
  ])('offers a visitor to %s', async (_, index, dialog) => {
    const element = await show({ isSignedIn: false });
    expect(actions(element)).toEqual(['Log in', 'Sign up']);

    element.querySelectorAll('button')[index].click();

    // The dialog is loaded when it is first opened, which can be slow on a busy machine.
    await vi.waitFor(() => expect(document.querySelector(dialog)).toBeTruthy(), { timeout: 4000 });
    TestBed.inject(MatDialog).closeAll();
  });

  it('shows the name of a signed-in user, linked to the account, and offers to sign out', async () => {
    const element = await show({ isSignedIn: true, name: 'Asha Rao', roles: ['customer'] });

    expect(actions(element)).toEqual(['Basket', 'Orders', 'Asha Rao', 'Sign out']);
    expect(element.querySelector('a[href="/profile"]')?.textContent?.trim()).toBe('Asha Rao');
    element.querySelector('button')!.click();
    expect(sessions.signOut).toHaveBeenCalled();
  });

  it.each<[Role[], string[]]>([
    [['customer'], ['Basket', 'Orders']],
    [['restaurant-staff'], []],
    [['driver'], ['Delivery']],
    [['admin'], ['Admin']],
    [
      ['customer', 'driver'],
      ['Basket', 'Orders', 'Delivery'],
    ],
  ])('links only to what %s may open', async (roles, links) => {
    const element = await show({ isSignedIn: true, name: 'Asha Rao', roles });

    expect(actions(element)).toEqual([...links, 'Asha Rao', 'Sign out']);
  });

  it.each([
    ['/', true],
    ['/?cityId=c2&q=dosa', true],
    ['/basket', false],
    ['/restaurants/a1', false],
  ])(
    'at %s, shows the city and the search instead of the link to the restaurants: %s',
    async (url, isShown) => {
      await TestBed.inject(Router).navigateByUrl(url);
      const element = await show();

      expect(!!element.querySelector('.tools')).toBe(isShown);
      expect(actions(element)).toEqual(isShown ? [] : ['Restaurants']);
      await vi.waitFor(() => expect(!!element.querySelector('app-landing-tools')).toBe(isShown));
    },
  );
});
