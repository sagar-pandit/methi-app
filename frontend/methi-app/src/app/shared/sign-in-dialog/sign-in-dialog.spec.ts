import { ApplicationRef, Injector } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { SessionService } from '../../core/auth/session.service';
import { openSignInDialog, SignInDialog } from './sign-in-dialog';

describe('SignInDialog', () => {
  const sessions = { signIn: vi.fn(), register: vi.fn() };
  let dialog: MatDialogRef<SignInDialog>;

  beforeEach(async () => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      providers: [{ provide: SessionService, useValue: sessions }],
    });
    dialog = openSignInDialog(TestBed.inject(Injector));
    await settle();
  });

  afterEach(async () => {
    dialog.close();
    await settle();
  });

  const settle = () => TestBed.inject(ApplicationRef).whenStable();

  function button(name: string): HTMLButtonElement {
    const buttons = Array.from(document.querySelectorAll('button'));
    return buttons.find(
      (one) => one.ariaLabel?.startsWith(name) || one.textContent?.trim().startsWith(name),
    )!;
  }

  async function type(number: string) {
    const box = document.querySelector<HTMLInputElement>('input[type=tel]')!;
    box.value = number;
    box.dispatchEvent(new Event('input'));
    box.dispatchEvent(new Event('blur'));
    await settle();
  }

  it('is named by its title', () => {
    const container = document.querySelector('[role=dialog]')!;
    const title = document.getElementById(container.getAttribute('aria-labelledby')!);

    expect(title?.textContent).toBe('Log in');
  });

  it('closes', async () => {
    const closed = vi.fn();
    dialog.afterClosed().subscribe(closed);

    button('Close').click();

    await vi.waitFor(() => expect(closed).toHaveBeenCalled());
  });

  it('signs in with email', () => {
    button('Continue with Email').click();

    expect(sessions.signIn).toHaveBeenCalled();
  });

  it('creates an account', () => {
    button('Create account').click();

    expect(sessions.register).toHaveBeenCalled();
  });

  it.each([
    ['', true, false],
    ['12345', true, true],
    ['9876543210', false, false],
    ['98765 43210', false, false],
  ])(
    'with the number "%s": Send OTP is off: %s, a problem is shown: %s',
    async (number, isOff, hasProblem) => {
      await type(number);

      expect(button('Send OTP').disabled).toBe(isOff);
      expect(!!document.querySelector('mat-error')).toBe(hasProblem);
    },
  );

  it('checks the number again for another country', async () => {
    await type('9876543210');

    button('Country: India +91').click();
    await settle();
    button('United Arab Emirates').click();
    await settle();

    expect(button('Country: United Arab Emirates +971')).toBeTruthy();
    expect(button('Send OTP').disabled).toBe(true);

    await type('501234567');
    expect(button('Send OTP').disabled).toBe(false);
  });
});
