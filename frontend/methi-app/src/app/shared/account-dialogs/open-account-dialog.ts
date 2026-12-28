import { Injector } from '@angular/core';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { SignInDialog } from './sign-in-dialog';
import { SignUpDialog } from './sign-up-dialog';

const dialogs = { 'sign-in': SignInDialog, 'sign-up': SignUpDialog };

export type AccountDialog = keyof typeof dialogs;

/** Opens one of the two dialogs, and the other one when the visitor switches to it. */
export function openAccountDialog(
  injector: Injector,
  name: AccountDialog,
): MatDialogRef<SignInDialog | SignUpDialog, AccountDialog> {
  const dialog = injector
    .get(MatDialog)
    .open<SignInDialog | SignUpDialog, never, AccountDialog>(dialogs[name], {
      width: '448px',
      maxWidth: 'calc(100vw - 32px)',
      maxHeight: 'calc(100dvh - 32px)',
      panelClass: 'account-panel',
      backdropClass: 'account-backdrop',
      autoFocus: 'dialog',
    });
  dialog.afterClosed().subscribe((other) => {
    if (other) {
      openAccountDialog(injector, other);
    }
  });
  return dialog;
}
