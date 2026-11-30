export type ConsentCategory = 'necessary' | 'preferences' | 'statistics' | 'marketing';

export const CONSENT_CATEGORIES: readonly ConsentCategory[] = ['necessary', 'preferences', 'statistics', 'marketing'];

export type ConsentChoices = Record<ConsentCategory, boolean>;

export type BannerReason = 'none' | 'no-consent' | 'policy-changed' | 'consent-expired';

export interface ConsentDecision {
  showBanner: boolean;
  reason: BannerReason;
  categories: ConsentChoices;
}
