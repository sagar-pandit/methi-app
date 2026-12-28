import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, ValidationErrors } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule } from '@angular/material/dialog';
import { MatDividerModule } from '@angular/material/divider';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { SessionService } from '../../core/auth/session.service';
import { Icon } from '../icon';
import { Country, countries } from './countries';

/**
 * Offers the ways to sign in. Only email works yet: the phone and Google have no backend.
 * Closes with "sign-up" to show the sign-up dialog instead.
 */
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
  styleUrls: ['./account-dialog.scss', './sign-in-dialog.scss'],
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
