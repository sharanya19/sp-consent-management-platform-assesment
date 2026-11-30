import { TestBed } from '@angular/core/testing';
import { provideMockStore } from '@ngrx/store/testing';
import { ConsentBanner } from './consent-banner';
import { BannerReason } from './consent.models';
import { initialState } from './consent.reducer';

function renderHeading(reason: BannerReason): string | undefined {
  TestBed.configureTestingModule({
    imports: [ConsentBanner],
    providers: [
      provideMockStore({
        initialState: {
          consent: {
            ...initialState,
            status: 'loaded',
            decision: {
              showBanner: true,
              reason,
              categories: { necessary: true, preferences: false, statistics: false, marketing: false },
            },
          },
        },
      }),
    ],
  });
  const fixture = TestBed.createComponent(ConsentBanner);
  fixture.detectChanges();
  return (fixture.nativeElement as HTMLElement).querySelector('h2')?.textContent?.trim();
}

describe('ConsentBanner', () => {
  it('tells visitors whose consent is a year old why they are being asked again', () => {
    expect(renderHeading('consent-expired')).toBe("It's been a year — please review your cookie choices");
  });

  it('still tells visitors when the cookie policy has changed', () => {
    expect(renderHeading('policy-changed')).toBe('Our cookie policy has changed');
  });

  it('uses the default heading for new visitors', () => {
    expect(renderHeading('no-consent')).toBe('We use cookies');
  });
});
