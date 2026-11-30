import { Component, computed, effect, inject, signal } from '@angular/core';
import { Store } from '@ngrx/store';
import { ConsentActions } from './consent.actions';
import { BannerReason, CONSENT_CATEGORIES, ConsentCategory, ConsentChoices } from './consent.models';
import { selectBannerReason, selectDecision, selectSaving, selectShowBanner } from './consent.selectors';

// Tells returning visitors why they're being asked again.
const HEADINGS: Record<BannerReason, string> = {
  none: 'We use cookies',
  'no-consent': 'We use cookies',
  'policy-changed': 'Our cookie policy has changed',
  'consent-expired': "It's been a year — please review your cookie choices",
};

const CATEGORY_TEXT: Record<ConsentCategory, { name: string; description: string }> = {
  necessary: { name: 'Necessary', description: 'Keeps the site working: security, sign-in and your cookie choice.' },
  preferences: { name: 'Preferences', description: 'Remembers settings like your language.' },
  statistics: { name: 'Statistics', description: 'Helps us understand how the site is used.' },
  marketing: { name: 'Marketing', description: 'Used to show you relevant ads.' },
};

@Component({
  selector: 'app-consent-banner',
  templateUrl: './consent-banner.html',
  styleUrl: './consent-banner.scss',
})
export class ConsentBanner {
  private readonly store = inject(Store);

  protected readonly visible = this.store.selectSignal(selectShowBanner);
  protected readonly saving = this.store.selectSignal(selectSaving);
  private readonly reason = this.store.selectSignal(selectBannerReason);
  private readonly decision = this.store.selectSignal(selectDecision);

  protected readonly categories = CONSENT_CATEGORIES;
  protected readonly text = CATEGORY_TEXT;
  protected readonly choices = signal<ConsentChoices>(allSetTo(false));

  /** Categories whose description is open. All start closed to keep the banner compact. */
  protected readonly openDetails = signal<Partial<Record<ConsentCategory, boolean>>>({});

  protected readonly heading = computed(() => HEADINGS[this.reason() ?? 'none']);

  constructor() {
    // Start the toggles from whatever the visitor chose last time.
    effect(() => {
      const decision = this.decision();
      if (decision) {
        this.choices.set({ ...decision.categories });
      }
    });
  }

  protected toggle(category: ConsentCategory, checked: boolean): void {
    this.choices.update((current) => ({ ...current, [category]: checked }));
  }

  protected toggleDetails(category: ConsentCategory): void {
    this.openDetails.update((open) => ({ ...open, [category]: !open[category] }));
  }

  protected acceptAll(): void {
    this.save(allSetTo(true));
  }

  protected rejectAll(): void {
    this.save(allSetTo(false));
  }

  protected saveChoices(): void {
    this.save(this.choices());
  }

  private save(categories: ConsentChoices): void {
    this.store.dispatch(ConsentActions.save({ categories: { ...categories, necessary: true } }));
  }
}

function allSetTo(value: boolean): ConsentChoices {
  return { necessary: true, preferences: value, statistics: value, marketing: value };
}
