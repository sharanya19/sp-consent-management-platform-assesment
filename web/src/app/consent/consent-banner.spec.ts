import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideMockStore } from '@ngrx/store/testing';
import { ConsentBanner } from './consent-banner';
import { BannerReason } from './consent.models';
import { initialState } from './consent.reducer';

function render(reason: BannerReason): ComponentFixture<ConsentBanner> {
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
  return fixture;
}

const element = (fixture: ComponentFixture<ConsentBanner>) => fixture.nativeElement as HTMLElement;

function renderHeading(reason: BannerReason): string | undefined {
  return element(render(reason)).querySelector('h2')?.textContent?.trim();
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

  it('shows readable category names, with Necessary always on and not switchable', () => {
    const banner = element(render('no-consent'));

    const names = [...banner.querySelectorAll('.name')].map((el) => el.textContent?.trim());
    expect(names).toEqual(['Necessary', 'Preferences', 'Statistics', 'Marketing']);
    expect(banner.querySelector('.badge')?.textContent?.trim()).toBe('Always on');
    expect(banner.querySelectorAll('input[role="switch"]')).toHaveLength(3);
  });

  it('hides descriptions until the eye button is pressed, then hides them again', () => {
    const fixture = render('no-consent');
    const banner = element(fixture);
    const eye = banner.querySelector<HTMLButtonElement>('button[aria-controls="cb-desc-marketing"]')!;
    const description = banner.querySelector<HTMLElement>('#cb-desc-marketing')!;

    expect([...banner.querySelectorAll<HTMLElement>('.desc')].every((d) => d.hidden)).toBe(true);
    expect(eye.getAttribute('aria-expanded')).toBe('false');
    expect(eye.getAttribute('aria-label')).toBe('Show details about Marketing');

    eye.click();
    fixture.detectChanges();
    expect(description.hidden).toBe(false);
    expect(eye.getAttribute('aria-expanded')).toBe('true');
    expect(eye.getAttribute('aria-label')).toBe('Hide details about Marketing');
    expect(banner.querySelector<HTMLElement>('#cb-desc-statistics')!.hidden).toBe(true);

    eye.click();
    fixture.detectChanges();
    expect(description.hidden).toBe(true);
  });
});
