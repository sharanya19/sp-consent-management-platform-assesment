import { inject } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, concatMap, map, of, switchMap } from 'rxjs';
import { ConsentActions } from './consent.actions';
import { ConsentApiService } from './consent-api.service';

export const loadConsent = createEffect(
  (actions$ = inject(Actions), api = inject(ConsentApiService)) =>
    actions$.pipe(
      ofType(ConsentActions.load),
      switchMap(() =>
        api.load().pipe(
          map((decision) => ConsentActions.loadSuccess({ decision })),
          catchError(() => of(ConsentActions.loadFailure({ error: 'Could not load your cookie settings.' }))),
        ),
      ),
    ),
  { functional: true },
);

export const saveConsent = createEffect(
  (actions$ = inject(Actions), api = inject(ConsentApiService)) =>
    actions$.pipe(
      ofType(ConsentActions.save),
      // Send every category, including the ones turned off, so the API can record a withdrawal.
      concatMap(({ categories }) =>
        api.save(categories).pipe(
          map(() => ConsentActions.saveSuccess({ categories })),
          catchError(() => of(ConsentActions.saveFailure({ error: 'Could not save your choice. Please try again.' }))),
        ),
      ),
    ),
  { functional: true },
);
