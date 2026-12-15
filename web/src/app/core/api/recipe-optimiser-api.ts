import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  CheckRequest,
  CheckResponse,
  OptimiseRequest,
  OptimiseResponse,
  PantryResponse,
  Recipe,
  SolversResponse,
  TargetRequest,
  TargetResponse,
} from '../models/api.models';
import { API_BASE_URL } from './api-base-url';

/**
 * The typed client for the Recipe Optimiser API. It is the only place that uses `HttpClient`;
 * everything else asks it for data. Failures arrive as `ApiError` (see the interceptor).
 */
@Injectable({ providedIn: 'root' })
export class RecipeOptimiserApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getRecipes(): Observable<Recipe[]> {
    return this.http.get<Recipe[]>(`${this.baseUrl}/recipes`);
  }

  getPantry(): Observable<PantryResponse> {
    return this.http.get<PantryResponse>(`${this.baseUrl}/pantry`);
  }

  getSolvers(): Observable<SolversResponse> {
    return this.http.get<SolversResponse>(`${this.baseUrl}/solvers`);
  }

  optimise(request: OptimiseRequest): Observable<OptimiseResponse> {
    return this.http.post<OptimiseResponse>(`${this.baseUrl}/meal-plans/optimise`, request);
  }

  forPeople(request: TargetRequest): Observable<TargetResponse> {
    return this.http.post<TargetResponse>(`${this.baseUrl}/meal-plans/for-people`, request);
  }

  check(request: CheckRequest): Observable<CheckResponse> {
    return this.http.post<CheckResponse>(`${this.baseUrl}/meal-plans/check`, request);
  }
}
