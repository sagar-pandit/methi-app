import { Component, computed, inject, OnInit } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatToolbarModule } from '@angular/material/toolbar';
import {
  IsActiveMatchOptions,
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
} from '@angular/router';
import { filter, map } from 'rxjs';
import { Role } from '../../core/auth/session.models';
import { SessionService } from '../../core/auth/session.service';
import { LandingTools } from '../../features/restaurants/landing-tools';

// The areas that only one role may open, in the order the header lists them.
const areas: { path: string; name: string; role: Role }[] = [
  { path: '/basket', name: 'Basket', role: 'customer' },
  { path: '/orders', name: 'Orders', role: 'customer' },
  { path: '/delivery', name: 'Delivery', role: 'driver' },
  { path: '/admin', name: 'Admin', role: 'admin' },
];

// Every address starts with "/", so the link to the restaurants needs the whole path to match.
const homeOnly: IsActiveMatchOptions = {
  paths: 'exact',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};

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
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  /** Only the landing page has a use for the city and the search. */
  protected readonly isLandingPage = computed(() => /^\/?([?#]|$)/.test(this.url()));
  protected readonly areas = areas;
  protected readonly homeOnly = homeOnly;

  ngOnInit(): void {
    // The page does not wait for this.
    void this.sessions.load();
  }
}
