import { inject, Injectable } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class NavigationHistoryService {
  private readonly router = inject(Router);

  private previousUrl: string | null = null;
  private currentUrl = this.router.url;
  private hasSeenNavigation = false;

  constructor() {
    this.router.events.pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd)).subscribe((event) => {
      const nextUrl = event.urlAfterRedirects;

      if (!this.hasSeenNavigation) {
        this.hasSeenNavigation = true;
        this.currentUrl = nextUrl;
        return;
      }

      if (nextUrl === this.currentUrl) {
        return;
      }

      this.previousUrl = this.currentUrl;
      this.currentUrl = nextUrl;
    });
  }

  backOrFallback(fallbackCommands: unknown[]): void {
    if (this.previousUrl) {
      window.history.back();
      return;
    }

    void this.router.navigate(fallbackCommands);
  }
}
