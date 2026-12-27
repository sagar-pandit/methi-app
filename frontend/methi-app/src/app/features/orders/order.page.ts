import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpClient, HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, effect, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { RequestStatus } from '../../shared/request-status/request-status';
import { retryOnce } from '../../shared/request-status/retry-once';
import { CancelOrderDialog } from './cancel-order.dialog';
import { canCancel, Order, REASON_WORDS, STATUS_WORDS, wasCharged } from './order.models';

/** How often an order that may still change is read again. */
export const REFRESH_MS = 3_000;

@Component({
  selector: 'app-order-page',
  imports: [CurrencyPipe, DatePipe, MatButtonModule, RequestStatus, RouterLink],
  templateUrl: './order.page.html',
  styleUrl: './order.page.scss',
  host: { class: 'narrow' },
})
export class OrderDetailsPage {
  /** The order's id from the address, such as `/orders/{id}`. */
  readonly id = input.required<string>();

  private readonly http = inject(HttpClient);
  private readonly dialog = inject(MatDialog);

  protected readonly order = httpResource<Order>(
    () => `/api/v1/orders/${encodeURIComponent(this.id())}`,
  );
  protected readonly retryIn = retryOnce(this.order);
  protected readonly statusWords = STATUS_WORDS;
  protected readonly reasonWords = REASON_WORDS;
  protected readonly canCancel = canCancel;
  protected readonly wasCharged = wasCharged;
  protected readonly busy = signal(false);
  protected readonly problem = signal('');

  constructor() {
    effect((onCleanup) => {
      // The next read is timed from the answer to the last one, so reads never pile up.
      // The answer to a cancellation is a local value.
      const isAnswered = ['resolved', 'local'].includes(this.order.status());
      if (!isAnswered || isFinal(this.order.value()!)) {
        return;
      }
      const timer = setTimeout(() => this.order.reload(), REFRESH_MS);
      onCleanup(() => clearTimeout(timer));
    });
  }

  protected async cancel(): Promise<void> {
    const dialog = this.dialog.open<CancelOrderDialog, void, boolean>(CancelOrderDialog);
    if (!(await firstValueFrom(dialog.afterClosed()))) {
      return;
    }

    this.busy.set(true);
    this.problem.set('');
    try {
      const path = `/api/v1/orders/${encodeURIComponent(this.id())}/cancel`;
      this.order.set(await firstValueFrom(this.http.post<Order>(path, null)));
    } catch (error) {
      this.problem.set(problemWords(error));
      this.order.reload();
    } finally {
      this.busy.set(false);
    }
  }
}

function problemWords(error: unknown): string {
  return error instanceof HttpErrorResponse && error.status === 409
    ? 'It is too late to cancel: the order has moved on.'
    : 'We could not cancel the order. Please try again.';
}

// A ready order rarely changes: only an administrator can still cancel it, which shows when the page is
// opened again. A cancelled order changes once more, when its money is back.
function isFinal(order: Order): boolean {
  if (order.status !== 'Cancelled') {
    return order.status === 'Ready';
  }

  return wasCharged(order)
    ? order.paymentRefunded
    : order.paymentReleased || order.cancellationReason === 'PaymentDeclined';
}
