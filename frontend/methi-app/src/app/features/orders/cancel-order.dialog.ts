import { Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule } from '@angular/material/dialog';

/** Asks before an order is cancelled. Closes with true to cancel it. */
@Component({
  selector: 'app-cancel-order-dialog',
  imports: [MatButtonModule, MatDialogModule],
  template: `
    <h2 mat-dialog-title>Cancel this order?</h2>
    <mat-dialog-content>
      <p>You will not be charged. A cancelled order cannot be brought back.</p>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="false">Keep order</button>
      <button mat-flat-button type="button" [mat-dialog-close]="true">Cancel order</button>
    </mat-dialog-actions>
  `,
})
export class CancelOrderDialog {}
