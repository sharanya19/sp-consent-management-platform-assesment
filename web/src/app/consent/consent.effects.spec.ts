import { Actions } from '@ngrx/effects';
import { firstValueFrom, of } from 'rxjs';
import { ConsentActions } from './consent.actions';
import { ConsentApiService } from './consent-api.service';
import { saveConsent } from './consent.effects';
import { ConsentChoices } from './consent.models';

describe('saveConsent effect', () => {
  it('sends every category, including the ones turned off', async () => {
    const categories: ConsentChoices = { necessary: true, preferences: false, statistics: true, marketing: false };
    const save = vi.fn().mockReturnValue(of(undefined));
    const api = { save } as unknown as ConsentApiService;
    const actions$ = of(ConsentActions.save({ categories })) as Actions;

    const result = await firstValueFrom(saveConsent(actions$, api));

    expect(save).toHaveBeenCalledWith(categories);
    expect(result).toEqual(ConsentActions.saveSuccess({ categories }));
  });
});
