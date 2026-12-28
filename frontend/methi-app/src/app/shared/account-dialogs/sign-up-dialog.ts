import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialogModule } from '@angular/material/dialog';
import { MatDividerModule } from '@angular/material/divider';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { SessionService } from '../../core/auth/session.service';
import { Icon } from '../icon';

/** Offers the ways to create an account. Closes with "sign-in" to show the sign-in dialog instead. */
@Component({
  selector: 'app-sign-up-dialog',
  imports: [
    Icon,
    MatButtonModule,
    MatCheckboxModule,
    MatDialogModule,
    MatDividerModule,
    MatFormFieldModule,
    MatInputModule,
    ReactiveFormsModule,
  ],
  templateUrl: './sign-up-dialog.html',
  styleUrls: ['./account-dialog.scss', './sign-up-dialog.scss'],
})
export class SignUpDialog {
  private readonly sessions = inject(SessionService);
  protected readonly form = new FormGroup({
    name: new FormControl('', [Validators.required, Validators.pattern(/\S/)]),
    email: new FormControl('', [Validators.required, Validators.email]),
    agreed: new FormControl(false, Validators.requiredTrue),
  });

  /** Keycloak's own page creates the account, and it asks for the name and email again. */
  protected create(): void {
    if (this.form.valid) {
      this.sessions.register();
    }
  }
}
