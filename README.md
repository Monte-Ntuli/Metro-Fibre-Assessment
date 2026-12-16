# Recipe Optimiser

A small meal-planning system that decides what to cook from a limited set of ingredients: an ASP.NET Core API and an Angular client that talks to it over HTTP.

- People edit the pantry, choose a solver and a tie-break rule, and see which dishes feed the most people.
- They can also build a plan by hand and check straight away whether the ingredients stretch to it.
- Every optimisation algorithm is written by hand, with no solver or optimisation libraries.

## The problem

| Recipe | Feeds | Dough | Meat | Lettuce | Tomato | Cheese | Cucumber | Olives |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Burger | 1 | 1 | 1 | 1 | 1 | 1 | – | – |
| Pie | 1 | 2 | 2 | – | – | – | – | – |
| Sandwich | 1 | 1 | – | – | – | – | 1 | – |
| Pasta | 2 | 2 | 1 | – | 1 | 2 | – | – |
| Salad | 3 | – | – | 2 | 2 | 2 | 1 | 1 |
| Pizza | 4 | 3 | – | – | 2 | 3 | – | 1 |
| **Available** | | **10** | **6** | **3** | **6** | **8** | **2** | **2** |

Choose how many of each recipe to make, in whole numbers, so that no ingredient is overused and as many people as possible are fed. This is a multi-dimensional bounded knapsack, a type of integer linear program:

    maximise    Σ fᵢ xᵢ
    subject to  Σ aᵢⱼ xᵢ ≤ bⱼ   for every ingredient j
                xᵢ ≥ 0, xᵢ an integer

where `xᵢ` is the number of recipe *i* made, `fᵢ` the people it feeds, `aᵢⱼ` the amount of ingredient *j* it uses and `bⱼ` the amount of ingredient *j* available.

## Recipe and pantry data

Recipes are read from `data/recipes.json` and stock from `data/pantry.json`, so a recipe can be added without recompiling. Loading reports every problem at once, each with the path of the offending value:

- "feeds" and every recipe quantity must be positive whole numbers;
- a recipe needs a name and at least one ingredient;
- recipe names, and ingredients within a recipe or the pantry, must be unique (letter case is ignored);
- pantry quantities must be zero or more;
- every ingredient a recipe uses must be listed in the pantry, with `0` if there is none in stock. This catches misspellings.

## Checking a plan

`PlanEvaluator` takes a hand-built or solver-built meal plan and reports the people fed and, for every ingredient, how much is used, left over or short. A plan is feasible when nothing is short. It is the single source of truth for ingredient accounting.

## Reference answer

The maximum is **12 people**. There are 260 feasible combinations, and five of them reach it:

| Burger | Pie | Sandwich | Pasta | Salad | Pizza | People fed |
|---:|---:|---:|---:|---:|---:|---:|
| 0 | 0 | 2 | 1 | 0 | 2 | 12 |
| 0 | 2 | 1 | 1 | 1 | 1 | 12 |
| 1 | 1 | 1 | 1 | 1 | 1 | 12 |
| 1 | 2 | 0 | 1 | 1 | 1 | 12 |
| 2 | 0 | 2 | 0 | 0 | 2 | 12 |

Because the best answer is not unique, every optimal plan is kept and a tie-break rule recommends one:

| Rule | Prefers | Picks on the reference data (burger, pie, sandwich, pasta, salad, pizza) |
|---|---|---|
| `fewest-leftovers` | The fewest ingredient units left, each counting the same | 1, 2, 0, 1, 1, 1 |
| `most-variety` | The most different recipes | 1, 1, 1, 1, 1, 1 |
| `fewest-dishes` | The fewest dishes to cook | 0, 0, 2, 1, 0, 2 |

Rules can be chained, each deciding only what the earlier ones leave level. Plans still level keep the order the solver lists them in, so all exact solvers recommend the same plan.

## Explaining a plan

The explanation says what to cook, how many people each dish feeds, what is left over and what limited the result. Because dishes are whole, "used up" alone does not show what matters, so each ingredient can also be given one extra unit and the problem solved again. The **binding constraint** is the ingredients whose extra unit feeds more people; if none does, it is the ingredients that are used up.

On the reference data one more cucumber, olive, cheese or dough would each feed one more person. That includes cucumber even though the `fewest-leftovers` plan leaves one over, because the best plan with three cucumbers is a different one.

## Feeding a set number of people

Sometimes the question is not "how many can I feed?" but "can I feed exactly N, and with what?". `POST /api/v1/meal-plans/for-people` takes a number of people and returns the dishes to cook for exactly that many.

It first finds the true maximum with branch-and-bound. A target at or above the maximum is answered by the best plans, and counts as met only if it equals the maximum. A target below it is searched by trying every count of every recipe and keeping the plans whose total is nearest the target, with two cuts: counts that overshoot by more than the best distance so far are skipped, and a branch is dropped when even every undecided recipe at its own maximum cannot get near enough. When two totals are equally close, the lower one wins, so the cook never makes more than asked when it can be avoided. Plans with the same total are ranked by the chosen tie-break rule.

If exactly N cannot be fed, the answer says so, gives the closest plan and states the most the pantry can feed. The worst case is that of the exhaustive solver, so the API's time limit applies, and more than 1,000 tied plans gives a 422, as elsewhere.

## Solvers

| Solver | Approach | Exact |
|---|---|---|
| Exhaustive | Tries every combination the stock allows. The baseline the others are tested against | Yes |
| Branch and bound | Depth-first search that prunes branches that cannot beat the best plan so far | Yes |
| Dynamic programming | Memoised search over the remaining stock | Yes |
| Greedy | Repeatedly cooks the best remaining dish by a simple rule | No |

Every solver implements `IMealPlanSolver`, and every plan it returns is checked by `PlanEvaluator`.

**Exhaustive.** Each recipe can be made at most `uᵢ` times, set by its scarcest ingredient, so there are up to `∏(uᵢ + 1)` combinations: `O(m · ∏(uᵢ + 1))` time for `m` ingredients. It returns every optimal plan. The product grows exponentially with the number of recipes (with a limit of 4 each, 6 recipes give about 15,600 combinations and 20 give about 95 trillion), so it is only practical for small problems.

**Branch and bound.** A depth-first search that decides the biggest dishes first, largest count first, and skips a branch when even an optimistic estimate cannot reach the best total found. It also returns every optimal plan, so only branches that cannot tie are skipped.

The estimate takes one ingredient at a time. Recipes that use it share what is left, so they feed at most that amount times their best people-per-unit ratio. Recipes that do not use it are each counted at their own maximum. Neither part can be beaten, so the sum never underestimates, and the smallest sum over all ingredients is used. The worst case is still exponential.

**Dynamic programming.** Answers "what is the most the remaining recipes can feed from this stock?" once per situation and remembers it, then follows those answers to list every optimal plan. A state is the next recipe to decide and the stock left, so there are at most `n × ∏(bⱼ + 1)` of them. That grows with the quantities, and exponentially with the number of ingredients: the reference stock allows about 175,000 stock vectors, while 20 ingredients with 10 units each allow about 7 × 10²⁰. The solver stops with a clear error after remembering 2,000,000 states.

**Greedy.** Cooks the best remaining dish until nothing more fits, and never goes back on a choice. It is very fast but returns one plan and can miss the maximum. Dishes that score the same are taken in the order the recipe file lists them.

| Rule | People fed on the reference data | Plan |
|---|---:|---|
| Biggest dish first (`greedy-biggest-dish`) | 11 | 2 pizzas, 1 pasta, 1 pie |
| Most people per unit of ingredient (`greedy-ratio`) | 12 | 2 pizzas, 1 pasta, 2 sandwiches |

The ratio rule reaching 12 here is luck of the data. With 10 flour, a dish feeding 7 from 6 flour and another feeding 5 from 5, both rules cook the first and feed 7, while two of the second feed 10. A greedy answer gives no sign that it is short, so it cannot be trusted without an exact solver to check it.

Search steps on the reference data, the three exact solvers finding the same five plans. A step means something slightly different in each (for dynamic programming it includes reading back the plans), so compare them loosely:

| Solver | Steps |
|---|---:|
| Exhaustive | 569 |
| Branch and bound | 52 |
| Dynamic programming | 376 |

Measured with BenchmarkDotNet on an Apple M4 Pro, mean time per solve:

| Solver | Reference problem | 15 recipes | 30 ingredients | Stock of 80 |
|---|---:|---:|---:|---:|
| Branch and bound | 9.4 µs | 217 µs | 102 µs | 1.0 ms |
| Exhaustive | 11.5 µs | 21.8 ms | 11.6 ms | 55.0 ms |
| Dynamic programming | 14.5 µs | 54.5 ms | 19.0 ms | 18.5 ms |
| Greedy (either rule, not exact) | 1.5 µs | 2.2 µs | 2.9 µs | 1.4 µs |

Branch and bound is the fastest exact solver on all four, which is why it is the default. [docs/solver-comparison.md](docs/solver-comparison.md) compares the solvers on correctness, complexity and speed, and when to use each. [docs/benchmarks.md](docs/benchmarks.md) has the problem definitions, memory use, the point where each solver stops being practical and how to rerun it all.

## Solution structure

```
RecipeOptimiser.slnx
data/                                 Seeded recipes and pantry stock
src/
  RecipeOptimiser.Domain/             Recipes, pantry, meal plans, feasibility
  RecipeOptimiser.Solvers/            The optimisation algorithms
  RecipeOptimiser.Api/                ASP.NET Core Web API (.NET 10)
  RecipeOptimiser.Cli/                Command-line tool
tests/
  RecipeOptimiser.UnitTests/          xUnit unit tests
  RecipeOptimiser.PropertyTests/      Property-based tests
  RecipeOptimiser.IntegrationTests/   API tests
benchmarks/
  RecipeOptimiser.Benchmarks/         Solver benchmarks
web/                                  Angular app (standalone components, router, Vitest)
docs/                                 Solver comparison and benchmark results
.github/workflows/ci.yml              Builds and tests both halves, separately and end to end
```

The domain depends on nothing else. The solvers depend on the domain, and the API and CLI are two interfaces over the same core.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (10.0.401 or newer)
- [Node.js](https://nodejs.org) 22.22.3+, 24.15+ or 26+, with npm

No database is needed.

## Run the backend

```bash
dotnet run --project src/RecipeOptimiser.Api --launch-profile http
```

- API: <http://localhost:5183/api/v1>
- Swagger UI: <http://localhost:5183/swagger>
- OpenAPI document: <http://localhost:5183/openapi/v1.json>

| Setting | Purpose | Default |
|---|---|---|
| `Cors__AllowedOrigins__0` ... | Origins allowed to call the API | `http://localhost:4200` |
| `Optimisation__TimeLimit` | Longest one request may spend solving | `00:00:10` |
| `SeedData__Directory` | Folder holding `recipes.json` and `pantry.json` | `data` next to the built API |

## Run the command-line tool

```bash
dotnet run --project src/RecipeOptimiser.Cli -- --pantry data/pantry.json --solver branch-and-bound --tie-break fewest-leftovers --all
```

The built program is called `optimise`. It uses the same solvers, tie-break rules and explanations as the API.

| Option | Purpose | Default |
|---|---|---|
| `--pantry <file>` | Pantry JSON file, in the format of `data/pantry.json` | the seeded pantry |
| `--recipes <file>` | Recipe JSON file, in the format of `data/recipes.json` | the seeded recipes |
| `--solver <name>` | One of the solvers above | `branch-and-bound` |
| `--tie-break <name>` | `fewest-leftovers`, `most-variety` or `fewest-dishes` | `fewest-leftovers` |
| `--all` | List every optimal plan, not just the recommended one | off |
| `--time-limit <secs>` | Stop if solving takes longer | no limit |

Ctrl+C stops a long search cleanly. Exit codes: 0 done, 1 could not solve (unreadable or invalid input, too large, out of time), 2 wrong usage, 130 cancelled.

## Run the frontend

```bash
cd web
npm ci
npm start
```

Open <http://localhost:4200>, with the API running. The app calls the API at the address in `web/src/environments/environment.development.ts` (`http://localhost:5183/api/v1`); a production build uses `/api/v1` on the same origin, from `environment.ts`.

The screens so far:

- **Recipes** lists each recipe with how many people it feeds and its ingredients.
- **Pantry** is a form with one field per ingredient. Each quantity must be a whole number from 0 to 1,000,000, the same rules the API applies, and a broken rule shows an inline message under that field. *Save pantry* applies the quantities for the Solve screen to use, and *Reset to default* restores the stock the API supplies.
- **Solve** starts with *Feed a set number of people*: enter a number and *Find the dishes* shows what to cook for exactly that many, or the closest the pantry allows, and says which. Below it, a second part feeds as many as possible. It has a solver picker, a tie-break picker and a *Solve* button. It solves with the saved pantry and shows the people fed, whether the answer is proven best or only an estimate, the plain-language explanation, what to cook, each ingredient's stock, use and leftover (limiting ones highlighted), what one more unit of each would feed, the other plans that tie, and the solver, time and steps taken. The tie-break picker applies to feeding a set number too; the greedy solvers give one estimate, so for them it changes nothing in Solve.
- **Plan builder** has one field per recipe for how many of that dish to cook. *Check plan* asks the API whether the saved pantry covers it, then says how many people it feeds, or exactly which ingredients are short and by how much, with a table of stock, need, leftover and missing. *Use the best plan from Solve* fills the fields from the last Solve result, and *Clear* sets them back to zero. Editing a count removes the previous result, so an out-of-date answer is never shown.

Both screens show a loading note while the data is on the way, and a failure message with a *Try again* button if it cannot be loaded. The structure:

```
web/src/app/
  core/api/          RecipeOptimiserApi, the only code that uses HttpClient
  core/interceptors/ turns problem details responses into user-friendly messages
  core/models/       typed request and response shapes, and ApiError
  state/             OptimiserStore, the one place state lives
  features/          one folder per screen: recipes, pantry, optimiser, plan-builder
  shared/            reusable pieces: load-state, error banner, quantity validators, placeholder, not-found
```

State uses Angular signals rather than NgRx. The state is small and each part is a single request that is loading, done or failed, so a store library's actions, reducers and effects would add code without adding clarity. Screens only read the store's signals and call its methods, so the signals could move behind a library later without changing them.

## Run the tests

Backend:

```bash
dotnet test
```

The unit tests cover the domain model, solvers and command-line tool. The integration tests run the real API in memory and call every endpoint. The property tests use FsCheck (test tooling only; the algorithms stay hand-written). Instead of fixed examples they state rules that must hold for every problem and let FsCheck try hundreds of random small problems per rule, shrinking any failure to a minimal one and printing the seed to replay it. The rules include:

- Every solver returns only plans that can be cooked, and feeding what it claims.
- All exact solvers agree on the maximum and on every optimal plan, and the recommended plan does not depend on which one ran.
- No solver, heuristic included, beats the optimum.
- More stock never feeds fewer people, and dropping a recipe never feeds more.
- The order of the recipes does not change the answer.
- Every tie-break rule picks an optimal plan that no other optimal plan beats.
- The plan for a set number of people is as close to the target as any plan can be, is a match exactly when the target is reachable, and takes the lower total when two are equally close.
- Checking a plan is consistent: used stock is what the dishes need, stock is left over or short but never both, and people fed is feeds times count.

To check these rules would notice a fault, I broke the code on purpose (a loosened branch-and-bound bound, an off-by-one shortfall, the wrong side of a tie) and confirmed several properties failed each time. The integration tests also cover edge cases: empty pantry, no recipes, stock of 1,000,000, size and range limits, duplicate names, oversize bodies, refused origins, time-outs for both solving endpoints, the OpenAPI document, 40 concurrent requests, and agreement between endpoints (every optimal plan passes `/check`, and feeding the maximum gives the same recommendation as optimising).

Frontend:

```bash
cd web
npm test -- --watch=false
npm run test:coverage   # also prints a coverage table
```

The frontend tests cover the API client and error interceptor, the store, every screen and shared component, and journeys across screens with the whole app routed and only the HTTP boundary faked: saving the pantry then solving with it, carrying the best plan into the Plan builder, keeping results when navigating away, and recovering from a failed load. Coverage is about 99% of lines. It is a guide to what is untested, not the goal: to check that the tests would notice a fault, I broke the code on purpose (the pantry never saving, the data reloading on every visit, a stale check kept, negatives allowed) and confirmed tests failed each time.

End to end:

```bash
cd web
npm run e2e
```

These use Playwright to drive a real browser against the real app and the real API, with nothing faked. Playwright starts both, or reuses them if they are already running. Locally they need Google Chrome installed, and take about 10 seconds. They cover solving for the reference answer, switching solver and tie-break, editing and resetting the pantry, feeding a set number of people, checking a hand-built plan, recovering when the API is unreachable, and every screen fitting a phone without scrolling sideways.

## API overview

| Method and path | Purpose |
|---|---|
| `GET /api/v1/recipes` | List the seeded recipes |
| `GET /api/v1/pantry` | The default pantry stock |
| `GET /api/v1/solvers` | The available solvers and tie-break rules |
| `POST /api/v1/meal-plans/optimise` | Best plan, all optimal plans, leftovers, binding ingredients and solve time |
| `POST /api/v1/meal-plans/for-people` | The plan that feeds exactly N people, or the closest one, with the most the pantry can feed |
| `POST /api/v1/meal-plans/check` | Whether a hand-built plan is feasible and how many it feeds |

Only `pantry` is required to optimise; `recipes`, `solver` and `tieBreak` are optional:

```bash
curl -X POST http://localhost:5183/api/v1/meal-plans/optimise \
  -H 'Content-Type: application/json' \
  -d '{"pantry":{"Cucumber":2,"Olives":2,"Lettuce":3,"Meat":6,"Tomato":6,"Cheese":8,"Dough":10}}'
```

Errors are RFC 9457 `ProblemDetails`; validation errors name each field.

| Status | Meaning |
|---|---|
| 200 | A result. A hand-built plan that is short of ingredients is a result too |
| 400 | Invalid input, including unknown fields |
| 422 | Valid, but too large to solve: out of time, too many tied plans or too many states |
| 500 | Unexpected failure |

A request may hold up to 30 recipes and 30 ingredients, numbers up to 1,000,000 and 256 KB in all. A solver lists at most 1,000 tied plans.

## Assumptions

- **Whole recipes.** A recipe can be made any whole number of times, including zero.
- **No substitutes.** Ingredients can't be substituted or split.
- **One portion each.** A recipe that "feeds 4" serves exactly four people.
- **Seeded recipes.** Recipes come from a data file; only the pantry needs to be editable in the app.
- **No accounts.** Authentication is not required.

## Trade-offs and limitations

- **Hand-written algorithms.** They show the working, but will not match a commercial solver on large problems.
- **Hand-written argument parsing.** The command line has few options, so it has no help-generating library, and the options are described in this README and by `--help`.
- **Limits instead of queuing.** Requests are capped and timed out, but there is no rate limiting, so many large requests at once would still load the server.
- **The extra-unit analysis is best effort.** If it runs out of time, the plan is still returned, without it, and the binding ingredients are those used up.
- **Exponential worst case.** Finding the exact optimum gets much slower as recipes and stock grow. With a 10 s limit, exhaustive search starts timing out around 30 recipes and branch and bound around 50, while dynamic programming hits its state limit from about 20. See [the benchmarks](docs/benchmarks.md).

## Continuous integration

`.github/workflows/ci.yml` builds and tests the .NET solution and the Angular app, and runs the end-to-end tests, on every push and pull request.
