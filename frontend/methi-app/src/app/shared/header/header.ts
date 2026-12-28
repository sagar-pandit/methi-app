import { Component, computed, inject, Injector, OnInit } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter, map } from 'rxjs';
import { Role } from '../../core/auth/session.models';
import { SessionService } from '../../core/auth/session.service';
import { LandingTools } from '../../features/restaurants/landing-tools';
import type { AccountDialog } from '../account-dialogs/open-account-dialog';

// The areas that only one role may open, in the order the header lists them.
const areas: { path: string; name: string; role: Role }[] = [
  { path: '/basket', name: 'Basket', role: 'customer' },
  { path: '/orders', name: 'Orders', role: 'customer' },
  { path: '/delivery', name: 'Delivery', role: 'driver' },
  { path: '/admin', name: 'Admin', role: 'admin' },
];

/** The top of every page: where to go, and whether you are signed in. */
@Component({
  selector: 'app-header',
  imports: [LandingTools, MatButtonModule, MatToolbarModule, RouterLink, RouterLinkActive],
  templateUrl: './header.html',
  styleUrl: './header.scss',
})
export class Header implements OnInit {
  protected readonly sessions = inject(SessionService);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  /** Shows the restaurants itself, so it has the city and the search instead of a link to them. */
  protected readonly isLandingPage = computed(() => /^\/?([?#]|$)/.test(this.url()));
  protected readonly areas = areas;

  ngOnInit(): void {
    // The page does not wait for this.
    void this.sessions.load();
  }

  protected async open(dialog: AccountDialog): Promise<void> {
    const { openAccountDialog } = await import('../account-dialogs/open-account-dialog');
    openAccountDialog(this.injector, dialog);
  }
}
