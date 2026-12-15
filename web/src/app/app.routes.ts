import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'recipes' },
  {
    path: 'recipes',
    title: 'Recipes',
    loadComponent: () => import('./features/recipes/recipes-page').then((m) => m.RecipesPage),
  },
  {
    path: 'pantry',
    title: 'Pantry',
    loadComponent: () => import('./features/pantry/pantry-page').then((m) => m.PantryPage),
  },
  {
    path: 'solve',
    title: 'Solve',
    loadComponent: () => import('./features/optimiser/optimiser-page').then((m) => m.OptimiserPage),
  },
  {
    path: 'plan-builder',
    title: 'Plan builder',
    loadComponent: () =>
      import('./features/plan-builder/plan-builder-page').then((m) => m.PlanBuilderPage),
  },
  {
    path: '**',
    title: 'Page not found',
    loadComponent: () => import('./shared/not-found/not-found').then((m) => m.NotFound),
  },
];
