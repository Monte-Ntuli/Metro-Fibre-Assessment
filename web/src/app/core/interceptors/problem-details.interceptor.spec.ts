import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';
import { ApiError } from '../models/api-error';
import { problemDetailsInterceptor } from './problem-details.interceptor';

describe('problemDetailsInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('passes successful responses through', () => {
    let result: unknown;
    http.get('/ok').subscribe((value) => (result = value));

    backend.expectOne('/ok').flush({ fine: true });

    expect(result).toEqual({ fine: true });
  });

  it('turns a problem details response into an ApiError', () => {
    let failure: unknown;
    http.post('/bad', {}).subscribe({ error: (error: unknown) => (failure = error) });

    backend
      .expectOne('/bad')
      .flush(
        { status: 400, errors: { solver: ['Choose one of: exhaustive.'] } },
        { status: 400, statusText: 'Bad Request' },
      );

    expect(failure).toBeInstanceOf(ApiError);
    expect((failure as ApiError).status).toBe(400);
    expect((failure as ApiError).fieldErrors).toEqual({ solver: ['Choose one of: exhaustive.'] });
  });

  it('turns a network failure into an ApiError', () => {
    let failure: unknown;
    http.get('/down').subscribe({ error: (error: unknown) => (failure = error) });

    backend.expectOne('/down').error(new ProgressEvent('error'));

    expect((failure as ApiError).message).toContain('Cannot reach the server');
  });

  it('leaves errors that are not HTTP failures alone', () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(
          withInterceptors([
            () => throwError(() => new TypeError('not an http error')),
            problemDetailsInterceptor,
          ]),
        ),
        provideHttpClientTesting(),
      ],
    });
    let failure: unknown;

    TestBed.inject(HttpClient)
      .get('/x')
      .subscribe({ error: (error: unknown) => (failure = error) });

    expect(failure).toBeInstanceOf(TypeError);
  });
});
