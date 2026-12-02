import { DestroyRef, Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { Observable, firstValueFrom } from 'rxjs';
import { AlertsApiService } from '../api/alerts-api.service';
import { categoryToApi, joinCabinet } from '../api/items-api.mapper';
import { AuthService } from '../auth/auth.service';
import { AppNotification, ItemFilter, NotifyChannel, SavedSearch } from '../models/models';
import { Matchable, defaultSearchName, newId, sameFilter, searchToFilter } from '../util/matching';

/** New notifications are picked up this often (and when the tab is shown again). */
const POLL_MS = 30_000;

/**
 * Saved searches and notifications of the signed-in user.
 *
 * The server owns them (/api/alerts): it saves the searches, and when someone posts an item
 * it creates a notification for every matching search. So they are the same on every device.
 * This store keeps a copy, updates it optimistically, and polls for new notifications.
 */
@Injectable({ providedIn: 'root' })
export class AlertsStore {
  private readonly api = inject(AlertsApiService);
  private readonly auth = inject(AuthService);
  private readonly me = computed(() => this.auth.currentUser()?.id);

  private readonly searchList = signal<SavedSearch[]>([]);
  private readonly notificationList = signal<AppNotification[]>([]);

  /** Notification ids already seen in this tab, so each one pops up once. */
  private known: Set<string> | null = null;
  private loadedFor: string | null = null;
  private loading: Promise<void> | null = null;

  readonly error = signal<string | null>(null);

  readonly searches = this.searchList.asReadonly();

  readonly notifications = computed(() =>
    [...this.notificationList()].sort((a, b) => b.createdAt.localeCompare(a.createdAt)),
  );

  readonly unreadCount = computed(() => this.notificationList().filter((n) => !n.read).length);

  constructor() {
    effect(() => {
      const me = this.me();
      untracked(() => {
        if (me) {
          if (this.loadedFor !== me) {
            this.clear();
            this.loadedFor = me;
          }
          void this.refresh();
        } else {
          this.clear();
        }
      });
    });

    const poll = () => {
      if (this.me() && document.visibilityState === 'visible') void this.refresh();
    };
    const timer = setInterval(poll, POLL_MS);
    document.addEventListener('visibilitychange', poll);
    inject(DestroyRef).onDestroy(() => {
      clearInterval(timer);
      document.removeEventListener('visibilitychange', poll);
    });
  }

  /** Load searches and notifications from the server. */
  refresh(): Promise<void> {
    const me = this.me();
    if (!me) return Promise.resolve();
    if (this.loading) return this.loading;

    this.loading = (async () => {
      try {
        const snapshot = await firstValueFrom(this.api.list(me));
        if (this.me() !== me) return; // signed out / switched user meanwhile
        this.searchList.set(snapshot.searches);
        this.notificationList.set(snapshot.notifications);
        this.error.set(null);
        this.popUpNew(snapshot.notifications);
      } catch (error) {
        this.error.set(error instanceof Error ? error.message : 'Could not load alerts.');
      } finally {
        this.loading = null;
      }
    })();
    return this.loading;
  }

  findSaved(filter: ItemFilter): SavedSearch | undefined {
    return this.searches().find((s) => sameFilter(searchToFilter(s), filter));
  }

  /** "Save search & notify me" button: save it, or remove it if it's already saved. */
  toggleSaved(filter: ItemFilter, channel: NotifyChannel = 'BROWSER'): void {
    const existing = this.findSaved(filter);
    if (existing) {
      this.remove(existing.id);
      return;
    }
    const me = this.me();
    if (!me) return;

    const search: SavedSearch = {
      id: newId('s'),
      userId: me,
      name: defaultSearchName(filter),
      category: filter.category,
      places: [...filter.places],
      query: filter.query?.trim() || undefined,
      channel,
      on: true,
      newMatches: 0,
    };
    if (channel === 'BROWSER') askForBrowserNotifications();
    this.searchList.update((list) => [...list, search]);
    this.send(this.api.save(search));
  }

  setOn(id: string, on: boolean): void {
    this.patchSearch(id, { on });
    this.send(this.api.update(id, { enabled: on }));
  }

  setChannel(id: string, channel: NotifyChannel): void {
    if (channel === 'BROWSER') askForBrowserNotifications();
    this.patchSearch(id, { channel });
    this.send(this.api.update(id, { browserNotifications: channel === 'BROWSER' }));
  }

  remove(id: string): void {
    this.searchList.update((list) => list.filter((s) => s.id !== id));
    this.send(this.api.remove(id));
  }

  /** Opened the search: its "N new" counter is seen. */
  clearMatches(id: string): void {
    const search = this.searchList().find((s) => s.id === id);
    if (!search?.newMatches) return;
    this.patchSearch(id, { newMatches: 0 });
    this.send(this.api.markSeen(id));
  }

  markRead(notification: AppNotification): void {
    if (notification.read) return;
    this.notificationList.update((list) =>
      list.map((n) => (n.id === notification.id ? { ...n, read: true } : n)),
    );
    // Only server notifications have a GUID id.
    if (isGuid(notification.id)) this.send(this.api.markRead(notification.id));
  }

  markAllRead(): void {
    if (this.unreadCount() === 0) return;
    this.notificationList.update((list) => list.map((n) => ({ ...n, read: true })));
    this.send(this.api.markAllRead());
  }

  /** Post form: how many other people's saved searches this draft would notify. */
  async countMatches(draft: Matchable & { placeDetail?: string }): Promise<number> {
    try {
      return await firstValueFrom(
        this.api.matchCount({
          name: draft.title.trim(),
          description: draft.description.trim(),
          category: categoryToApi(draft.category),
          cabinet: joinCabinet(draft.place, draft.placeDetail),
        }),
      );
    } catch {
      return 0;
    }
  }

  /** Run a write; if it fails, show the error and reload the server's truth. */
  private send(request: Observable<unknown>): void {
    firstValueFrom(request).then(
      () => this.error.set(null),
      (error: unknown) => {
        this.error.set(error instanceof Error ? error.message : 'Could not save the change.');
        void this.refresh();
      },
    );
  }

  private patchSearch(id: string, patch: Partial<SavedSearch>): void {
    this.searchList.update((list) => list.map((s) => (s.id === id ? { ...s, ...patch } : s)));
  }

  /** Browser pop-up for notifications that arrived since the last load (not on the first one). */
  private popUpNew(notifications: AppNotification[]): void {
    if (this.known === null) {
      this.known = new Set(notifications.map((n) => n.id));
      return;
    }
    const fresh = notifications.filter((n) => !this.known!.has(n.id));
    fresh.forEach((n) => this.known!.add(n.id));
    const toShow = fresh.filter((n) => !n.read && n.browser);
    if (toShow.length > 0) showBrowserNotification(toShow);
  }

  private clear(): void {
    this.searchList.set([]);
    this.notificationList.set([]);
    this.known = null;
    this.loadedFor = null;
    this.error.set(null);
  }
}

function isGuid(value: string): boolean {
  return /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value);
}

function askForBrowserNotifications(): void {
  if (typeof Notification === 'undefined') return;
  if (Notification.permission === 'default') void Notification.requestPermission();
}

/** A system notification while the site is open in some tab (there is no push server). */
function showBrowserNotification(notifications: AppNotification[]): void {
  if (typeof Notification === 'undefined' || Notification.permission !== 'granted') return;
  try {
    const [first] = notifications;
    const note = new Notification(first.title, {
      body:
        notifications.length > 1
          ? `${first.sub} · and ${notifications.length - 1} more`
          : first.sub,
      tag: `alert-${first.id}`,
    });
    note.onclick = () => {
      window.focus();
      window.location.assign(notifications.length > 1 ? '/alerts' : first.link);
    };
  } catch {
    /* some browsers (Android Chrome) only allow notifications from a service worker */
  }
}
