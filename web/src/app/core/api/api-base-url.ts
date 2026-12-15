import { InjectionToken } from '@angular/core';
import { environment } from '../../../environments/environment';

/** Where the API lives. Comes from the environment files; tests and deployments can override it. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => environment.apiBaseUrl,
});
