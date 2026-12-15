/** Request and response shapes of the Recipe Optimiser API. They mirror the backend contracts. */

/** Units of each ingredient, by ingredient name. */
export type Quantities = Record<string, number>;

export interface Recipe {
  name: string;
  feeds: number;
  ingredients: Quantities;
}

export interface PantryResponse {
  pantry: Quantities;
}

export interface SolverInfo {
  name: string;
  isExact: boolean;
}

export interface SolversResponse {
  solvers: SolverInfo[];
  tieBreakRules: string[];
  defaultSolver: string;
  defaultTieBreak: string;
}

export interface OptimiseRequest {
  pantry: Quantities;
  /** Omit to use the seeded recipes. */
  recipes?: Recipe[];
  /** Omit for the default solver. */
  solver?: string;
  /** Omit for the default tie-break rule. */
  tieBreak?: string;
}

export interface Dish {
  recipe: string;
  count: number;
  peopleFed: number;
}

export interface IngredientUsage {
  ingredient: string;
  available: number;
  used: number;
  leftover: number;
  shortfall: number;
}

export interface BestPlan {
  dishes: Dish[];
  ingredients: IngredientUsage[];
}

export interface PlanCounts {
  counts: Quantities;
}

export interface ExtraUnitGain {
  ingredient: string;
  extraPeopleFed: number;
}

export interface OptimiseResponse {
  solver: string;
  tieBreak: string;
  isOptimal: boolean;
  peopleFed: number;
  solveTimeMilliseconds: number;
  nodesVisited: number;
  bestPlan: BestPlan;
  /** Empty for a solver that is not exact. */
  optimalPlans: PlanCounts[];
  bindingIngredients: string[];
  extraUnitGains: ExtraUnitGain[];
  explanation: string;
}

export interface CheckRequest {
  pantry: Quantities;
  /** How many times to make each recipe, by name. */
  counts: Quantities;
  recipes?: Recipe[];
}

export interface CheckResponse {
  isFeasible: boolean;
  peopleFed: number;
  ingredients: IngredientUsage[];
  shortages: IngredientUsage[];
}

export interface TargetRequest {
  people: number;
  pantry: Quantities;
  /** Omit to use the seeded recipes. */
  recipes?: Recipe[];
  /** Omit for the default tie-break rule. */
  tieBreak?: string;
}

export interface TargetResponse {
  targetPeople: number;
  /** False when exactly that many cannot be fed; the plan is then the closest one. */
  isExactMatch: boolean;
  peopleFed: number;
  maxPeopleFed: number;
  tieBreak: string;
  solveTimeMilliseconds: number;
  nodesVisited: number;
  bestPlan: BestPlan;
  /** Other plans that feed the same number. */
  otherPlans: PlanCounts[];
  explanation: string;
}
