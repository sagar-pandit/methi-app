import { ApplicationRef, Injector } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { SessionService } from '../../core/auth/session.service';
import { openAccountDialog } from './open-account-dialog';

describe('SignUpDialog', () => {
  const sessions = { signIn: vi.fn(), register: vi.fn() };

  beforeEach(async () => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      providers: [{ provide: SessionService, useValue: sessions }],
    });
    openAccountDialog(TestBed.inject(Injector), 'sign-up');
    await settle();
  });

  afterEach(async () => {
    TestBed.inject(MatDialog).closeAll();
    await settle();
  });

  const settle = () => TestBed.inject(ApplicationRef).whenStable();

  const find = <T extends HTMLElement>(selector: string) => document.querySelector<T>(selector)!;

  async function fill(name: string, email: string, agrees: boolean) {
    for (const [label, value] of [
      ['Full Name', name],
      ['Email', email],
    ]) {
      const box = find<HTMLInputElement>(`input[aria-label="${label}"]`);
      box.value = value;
      box.dispatchEvent(new Event('input'));
      box.dispatchEvent(new Event('blur'));
    }

    if (agrees) {
      find('input[type=checkbox]').click();
    }

    await settle();
  }

  function problems() {
    return Array.from(document.querySelectorAll('mat-error')).map((one) => one.textContent);
  }

  it('starts without problems and cannot be sent', () => {
    expect(find('h2').textContent).toBe('Sign up');
    expect(problems()).toEqual([]);
    expect(find<HTMLButtonElement>('.main').disabled).toBe(true);
  });

  it('goes on to create the account when everything is filled in', async () => {
    await fill('Asha Rao', 'asha@example.com', true);

    find('.main').click();

    expect(problems()).toEqual([]);
    expect(sessions.register).toHaveBeenCalled();
  });

  it.each([
    ['no name', '  ', 'asha@example.com', true, ['Enter your full name.']],
    ['a wrong email', 'Asha Rao', 'asha', true, ['Enter a valid email address.']],
    ['no agreement', 'Asha Rao', 'asha@example.com', false, []],
  ])('cannot be sent with %s', async (_, name, email, agrees, expected) => {
    await fill(name, email, agrees);
    find('form').dispatchEvent(new Event('submit'));

    expect(find<HTMLButtonElement>('.main').disabled).toBe(true);
    expect(problems()).toEqual(expected);
    expect(sessions.register).not.toHaveBeenCalled();
  });

  it('switches to signing in and back', async () => {
    find('.switch').click();
    await vi.waitFor(() => expect(find('app-sign-in-dialog')).toBeTruthy());
    expect(find('app-sign-up-dialog')).toBeNull();

    find('.switch').click();
    await vi.waitFor(() => expect(find('app-sign-up-dialog')).toBeTruthy());
    expect(find('app-sign-in-dialog')).toBeNull();
  });
});
