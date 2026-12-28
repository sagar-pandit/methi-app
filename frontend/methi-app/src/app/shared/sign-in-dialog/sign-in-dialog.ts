import { Component, Injector, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, ValidationErrors } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatDividerModule } from '@angular/material/divider';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { SessionService } from '../../core/auth/session.service';
import { Icon } from '../icon';
import { Country, countries } from './countries';

/** Offers the ways to sign in. Only email works yet: the phone and Google have no backend. */
@Component({
  selector: 'app-sign-in-dialog',
  imports: [
    Icon,
    MatButtonModule,
    MatDialogModule,
    MatDividerModule,
    MatFormFieldModule,
    MatInputModule,
    MatMenuModule,
    ReactiveFormsModule,
  ],
  templateUrl: './sign-in-dialog.html',
  styleUrl: './sign-in-dialog.scss',
})
export class SignInDialog {
  protected readonly sessions = inject(SessionService);
  protected readonly countries = countries;
  protected readonly country = signal(countries[0]);
  protected readonly phone = new FormControl('', {
    nonNullable: true,
    validators: (control) => this.checkNumber(control.value),
  });

  protected choose(country: Country): void {
    this.country.set(country);
    this.phone.updateValueAndValidity();
  }

  private checkNumber(typed: string): ValidationErrors | null {
    const digits = typed.replace(/[\s-]/g, '');
    return !digits || this.country().mobile.test(digits) ? null : { mobile: true };
  }
}

/** Kept beside the dialog, so that the header can load both when they are first needed. */
export function openSignInDialog(injector: Injector): MatDialogRef<SignInDialog> {
  return injector.get(MatDialog).open(SignInDialog, {
    width: '448px',
    maxWidth: 'calc(100vw - 32px)',
    maxHeight: 'calc(100dvh - 32px)',
    panelClass: 'sign-in-panel',
    backdropClass: 'sign-in-backdrop',
    autoFocus: 'dialog',
  });
}
