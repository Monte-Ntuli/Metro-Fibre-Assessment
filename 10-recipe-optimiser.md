# Recipe Optimiser

Your task is to build a full stack application that decides which meals to cook from a limited set of ingredients so that **as many people as possible are fed**. Each recipe uses a fixed amount of each ingredient and feeds a fixed number of people. The application must find the best combination, explain it, and prove it is optimal.

The backend is a **C# .NET API** and the frontend is an **Angular** application that consumes it. **Everything is built from scratch.** The optimisation algorithms are written by hand, with no third-party solver or optimisation libraries. Libraries are allowed only for infrastructure: testing, benchmarking, API documentation and the Angular framework itself.

This is a small version of a classic optimisation problem, the **multi-dimensional bounded knapsack**, a type of **integer linear program**. The same maths sits behind production planning, portfolio construction and resource allocation. The purpose of this project is to show that you can recognise the problem type, solve it correctly with your own algorithms, compare approaches, and deliver it through clean, tested full stack software.

The project is built **piece by piece**. Each milestone below is a working, tested increment, delivered as its own branch and pull request. The history should read like a story of the solution getting better.

## The Problem

### Recipes

| Recipe | Feeds | Dough | Meat | Lettuce | Tomato | Cheese | Cucumber | Olives |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Burger | 1 | 1 | 1 | 1 | 1 | 1 | – | – |
| Pie | 1 | 2 | 2 | – | – | – | – | – |
| Sandwich | 1 | 1 | – | – | – | – | 1 | – |
| Pasta | 2 | 2 | 1 | – | 1 | 2 | – | – |
| Salad | 3 | – | – | 2 | 2 | 2 | 1 | 1 |
| Pizza | 4 | 3 | – | – | 2 | 3 | – | 1 |

### Available ingredients

| Ingredient | Quantity |
|---|---:|
| Cucumber | 2 |
| Olives | 2 |
| Lettuce | 3 |
| Meat | 6 |
| Tomato | 6 |
| Cheese | 8 |
| Dough | 10 |

### The goal

Choose how many of each recipe to make (whole numbers, zero or more) so that:

- no ingredient is used more than is available, and
- the total number of people fed is as large as possible.

In mathematical form, with xᵢ the number of recipe i made, fᵢ the people it feeds, aᵢⱼ the amount of ingredient j it uses and bⱼ the amount of ingredient j available:

    maximise    Σ fᵢ xᵢ
    subject to  Σ aᵢⱼ xᵢ ≤ bⱼ   for every ingredient j
                xᵢ ≥ 0, xᵢ an integer

## Reference Result

An exhaustive search over all 260 feasible combinations gives a maximum of **12 people fed**, reached by **five different combinations**:

| # | Burger | Pie | Sandwich | Pasta | Salad | Pizza | People fed |
|---|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0 | 0 | 2 | 1 | 0 | 2 | 12 |
| 2 | 0 | 2 | 1 | 1 | 1 | 1 | 12 |
| 3 | 1 | 1 | 1 | 1 | 1 | 1 | 12 |
| 4 | 1 | 2 | 0 | 1 | 1 | 1 | 12 |
| 5 | 2 | 0 | 2 | 0 | 0 | 2 | 12 |

Use these as the expected values in your tests. Because there is more than one optimal answer, the application must either return all of them or apply a documented tie-break rule (see Milestone 5).

## Milestones

Each milestone is one branch and one pull request, with tests, and leaves `main` working. Milestones 1 to 7 are the C# backend; milestones 8 to 10 are the Angular frontend; milestones 11 and 12 finish the project.

### Milestone 1: Domain model and data

- Model `Ingredient`, `Recipe` (name, people fed, ingredient amounts), `Pantry` (available stock) and `MealPlan` (recipe counts).
- Seed recipes and pantry stock from a JSON file, not from code, so new recipes can be added without recompiling.
- Validate the data on load: positive quantities, at least one ingredient per recipe, a positive "feeds" value, no duplicate names, and no recipe that uses an ingredient the pantry has never heard of (or a documented rule for it).
- Domain objects are immutable.

**Shows:** domain modelling, configuration over code, validation.

### Milestone 2: Feasibility and ingredient accounting

- Given a meal plan, calculate the ingredients used, the leftovers and the people fed.
- Report clearly whether the plan is feasible, and if not, which ingredients are short and by how much.
- This becomes the single source of truth that every solver uses to check its answers.

**Shows:** a correct core that everything else builds on.

### Milestone 3: Exhaustive solver (baseline)

- Enumerate every combination of recipe counts, using each recipe's maximum possible count (limited by its scarcest ingredient) as the upper bound.
- Keep the best total and **all** combinations that reach it.
- Confirm it finds 12 people and exactly the five combinations in the reference table.
- State the time complexity, and explain why it grows too fast for larger problems.

**Shows:** a correct baseline that faster solvers can be tested against.

### Milestone 4: Smarter solvers, written by hand

Implement each of these behind a common `IMealPlanSolver` interface. No optimisation libraries.

- **Branch and bound:** depth-first search that prunes any branch whose optimistic upper bound can't beat the best answer found so far. Start with a simple bound (for example, remaining stock of the scarcest ingredient × the best feeds-per-unit ratio), and explain why it never underestimates.
- **Dynamic programming** over the remaining ingredient stock, with memoisation. Explain the state space and when it becomes too large.
- **Greedy heuristic:** repeatedly cook the best remaining dish by a simple rule. On this data, "biggest dish first" (cook the dish that feeds the most people) stops at **11 people**, one short of the optimum. A ratio rule, such as people fed per unit of ingredient, happens to reach 12 here, but nothing guarantees that. Show both results, and explain why greedy can't be trusted without an exact solver to check it.
- **Advanced (optional): a hand-written simplex method** to solve the LP relaxation (the same problem with fractional recipe counts allowed). Use it as a much tighter bound in branch and bound, and compare how many nodes each bound visits.

Every exact solver must return the same maximum as the exhaustive solver, checked by tests.

**Shows:** algorithm design from first principles, trade-offs, and knowing when a heuristic is good enough.

### Milestone 5: Ties and explanations

- When several plans feed the same number of people, apply a configurable tie-break rule. For example:
  - fewest leftover ingredients
  - most variety (most distinct recipes)
  - fewest dishes to cook
- Explain the chosen plan in plain language: what to cook, how many people each dish feeds, what's left over, and which ingredient limited the result (the binding constraint).
- Optional: for each ingredient, calculate how many more people could be fed with one more unit of it, by re-solving with the extra unit. This shows which ingredient is worth buying more of.

**Shows:** turning a mathematical answer into a useful decision.

### Milestone 6: Optimisation API

Build an ASP.NET Core API that any frontend could consume, not just Angular:

| Method and path | Purpose |
|---|---|
| `GET /api/v1/recipes` | List the seeded recipes |
| `GET /api/v1/pantry` | Return the default pantry stock |
| `GET /api/v1/solvers` | List the available solvers and tie-break rules |
| `POST /api/v1/meal-plans/optimise` | Take recipes (optional, defaults to the seeded set), a pantry, a solver and a tie-break rule; return the best plan, all optimal plans, leftovers, the binding constraint and the solve time |
| `POST /api/v1/meal-plans/check` | Check whether a user-built plan is feasible and how many it feeds |

- Request and response models are DTOs, separate from the domain types.
- Return every error as RFC 9457 `ProblemDetails`, with field-level validation messages.
- Use correct status codes: 200 for results, 400 for invalid input, 422 if you choose to separate "valid but unsolvable" input, and 500 only for unexpected failures.
- Interactive OpenAPI (Swagger) documentation, available alongside the running API.
- Configure CORS so the Angular development server can call the API.

**Shows:** API-first design, clear contracts and error handling.

### Milestone 7: Command-line tool

- `optimise --pantry pantry.json --solver branch-and-bound --tie-break fewest-leftovers` prints the best plan, with an option to list all optimal plans.
- Uses the same domain and solvers as the API, with no duplicated logic.

**Shows:** one core behind several interfaces.

### Milestone 8: Angular application shell

- Create the Angular app with standalone components and the Angular router.
- Build a typed API client service in its own layer (`core/api`), so components never call `HttpClient` directly.
- Handle state with Angular signals, or NgRx if you prefer a store library. Explain the choice.
- An HTTP interceptor that turns `ProblemDetails` responses into user-friendly messages.
- Keep the API base URL in environment configuration.

**Shows:** a clean frontend structure, with UI, state and API access kept separate.

### Milestone 9: Angular optimiser screens

- **Pantry editor:** a reactive form for ingredient quantities, with validation that matches the backend's rules (whole numbers, zero or more). Show clear inline errors.
- **Recipe list:** each recipe with its ingredients and how many people it feeds.
- **Solve:** choose a solver and a tie-break rule, run the optimisation, and show:
  - the recommended plan, with dish counts and total people fed
  - all optimal plans, when there is more than one
  - leftover ingredients, and which ingredient limited the result
  - the solve time per solver, so the user can compare them
- **Plan builder:** the user picks dish counts by hand and sees straight away whether the plan is feasible, using the `check` endpoint.
- Loading, empty, success and error states on every screen.
- A "reset to default pantry" action.
- Readable layout that works on a laptop and a phone.

**Shows:** forms, validation, state handling and clear user feedback.

### Milestone 10: Angular tests

- Unit tests for the API service (with a mocked HTTP backend), the state logic, the form validators and the main components, using the Angular CLI's default test runner.
- Optional: end-to-end tests with Playwright covering the main flow (edit pantry, solve, read the result).

**Shows:** frontend code that is tested, not just clicked through.

### Milestone 11: Testing beyond examples

- **Property-based tests** (FsCheck or CsCheck) on the backend that generate random recipes and pantries and check that:
  - every plan returned is feasible
  - every exact solver agrees with the exhaustive solver on small random problems
  - adding ingredients to the pantry never reduces the people fed
- **Integration tests** for every endpoint using `WebApplicationFactory`, including status codes and the `ProblemDetails` shape.
- Edge cases: an empty pantry, a pantry that can't make any recipe, a recipe that feeds 0, very large quantities.

**Shows:** confidence that goes beyond the one worked example.

### Milestone 12: Performance

- Benchmark each solver with BenchmarkDotNet on the reference problem and on larger generated problems (more recipes, more ingredients, bigger quantities).
- Show where exhaustive search stops being practical and how far each smarter solver scales.
- Publish the results with the machine specification.

**Shows:** measured, not guessed, performance.

## Scope Assumptions

- Recipes can be made any whole number of times, including zero.
- Ingredients can't be substituted or split.
- Every person eats exactly one portion, so a recipe that "feeds 4" serves four people.
- No authentication is required.
- Recipes are seeded. Editing recipes in the UI is optional; editing the pantry is required.

## Review Criteria

### GitHub Submission

- The C# backend and the Angular frontend live in one repository.
- `.gitignore` is present, covering .NET output and `node_modules`.
- Commits follow the Git standards at the end of this file, with one milestone per branch.
- `main` builds and runs at every merge.
- Bonus: a tag per milestone and automated builds for both backend and frontend.

### Documentation

- The README states the problem, the mathematical model, the reference answer, and how to run the API, the CLI and the Angular app.
- A short write-up compares the solvers: correctness, complexity and measured speed.
- Public C# types have XML documentation comments.

### Solution Structure

    recipe-optimiser/
    ├── src/
    │   ├── RecipeOptimiser.Domain/     recipes, pantry, meal plans, feasibility
    │   ├── RecipeOptimiser.Solvers/    exhaustive, branch and bound, DP, greedy, (simplex)
    │   ├── RecipeOptimiser.Api/        endpoints, DTOs, validation, OpenAPI
    │   └── RecipeOptimiser.Cli/        command-line tool
    ├── tests/
    │   ├── RecipeOptimiser.UnitTests/
    │   ├── RecipeOptimiser.PropertyTests/
    │   └── RecipeOptimiser.IntegrationTests/
    ├── benchmarks/
    ├── web/                            Angular app
    │   └── src/app/
    │       ├── core/                   API client, interceptors, models
    │       ├── state/                  signals or store
    │       ├── features/               pantry, recipes, optimiser, plan builder
    │       └── shared/                 reusable components
    ├── data/                           recipes.json and pantry.json
    └── docs/

### SOLID and Design

- One solver interface, many implementations. A new solver can be added without changing the API, the CLI, the Angular app or the tests that compare solvers.
- Tie-break rules are separate, composable strategies.
- The domain has no dependency on the solvers, the API or the CLI.
- In Angular, components handle display only; services handle API calls; state lives in one place.

## Technical Expectations

- **Backend:** C# on .NET 10, ASP.NET Core, OpenAPI/Swagger, xUnit, FsCheck or CsCheck, BenchmarkDotNet
- **Frontend:** Angular (current version), TypeScript in strict mode, reactive forms, signals or NgRx
- **No third-party optimisation or solver libraries.** All algorithms are your own.
- GitHub Actions CI that builds and tests both the backend and the frontend
- A README with setup, run and test steps for both

## Optional Enhancements

- The hand-written simplex method and LP-relaxation bound (Milestone 4)
- A visualisation of the branch-and-bound search tree in Angular
- Costs per ingredient, solving for the cheapest plan that feeds a target number of people
- A minimum number of each recipe (for example "at least one salad")
- Recipe editing in the UI
- Docker Compose to run the API and the Angular app with one command

## README Must Cover

- The problem and its mathematical model
- The reference answer and how ties are handled
- How each solver works and how they compare
- How to run the API, the CLI, the Angular app and all the tests
- Assumptions, trade-offs and limitations

## Suggested Build Order

1. `chore/solution-setup`: .NET solution, Angular workspace, CI, README skeleton
2. `feat/domain-model`: recipes, pantry and JSON seeding with validation
3. `feat/feasibility-check`: ingredient accounting and leftovers
4. `feat/exhaustive-solver`: baseline with all optimal plans
5. `feat/branch-and-bound-solver`: pruned search
6. `feat/dynamic-programming-solver`: memoised search over remaining stock
7. `feat/greedy-heuristic`: heuristics and their optimality gap
8. `feat/tie-breaks-explanations`: tie-break rules and plain-language output
9. `feat/optimise-api`: endpoints, DTOs, ProblemDetails and OpenAPI
10. `feat/cli`: command-line tool
11. `feat/web-app-shell`: Angular structure, API service, state, interceptor
12. `feat/web-pantry-and-recipes`: pantry form and recipe list
13. `feat/web-optimiser-results`: solve screen and results
14. `feat/web-plan-builder`: hand-built plans with live feasibility
15. `test/web-unit-tests`: Angular tests
16. `test/property-and-integration`: backend property and integration tests
17. `perf/solver-benchmarks`: benchmarks and scaling results
18. `feat/simplex-lp-bound` (optional): hand-written simplex
19. `docs/solver-comparison`: final write-up

## Summary

A successful project solves the puzzle correctly with your own algorithms, proves the answer is optimal, explains it clearly in an Angular interface, and shows how the approach scales. Clear modelling, solvers that agree with each other and a clean separation between the C# API and the Angular app matter more than the number of solvers or features.

---

# Git history and commit standards

Follow these when drafting commit messages, branch names and PR descriptions.

## Who commits

Claude never commits, stages, pushes or opens PRs. The user does that. When asked, Claude drafts the commit message and PR description, and the user uses them.

## Branching

- Every change gets its own branch cut from `development`. Never work directly on `development`, `staging` or `main`.
- Branch names are `<type>/<kebab-case-summary>`, using the same types as commits: `feat/exhaustive-solver`, `fix/pantry-validation`, `chore/readme-ci`.
- Angular work is prefixed `web-` (`feat/web-plan-builder`). C# backend work has no prefix (`feat/optimise-api`).
- Check `git branch --show-current` and `git status` before starting work.
- One milestone or fix per branch, merged by pull request into `development`.

## Commit messages

Conventional Commits, with one commit per branch for most work.

    <type>[(scope)]: <summary>

- **Types in use:** `feat`, `fix`, `perf`, `chore`, `test`, `docs`.
- **Scope** is optional. The only scope in use is `web`, for Angular-only changes: `feat(web): show leftovers next to the chosen plan`. Leave it off for backend or full-stack changes.
- **Summary:** imperative mood, lowercase after the colon, no trailing full stop. Describe the outcome, not the files touched. Aim for 72 characters or fewer, and don't let it get truncated.
  - Good: `feat: find every plan that feeds the most people`
  - Good: `perf: prune branches that cannot beat the best plan so far`
  - Good: `fix(web): keep the pantry form valid after a reset`
  - Avoid: a leading space, or an ellipsis from a cut-off subject.
- **Body:** usually omitted. `perf:` commits include before and after timings. A change to solver results explains why.

## Pull requests

- Merge with a merge commit (`Merge pull request #N from <owner>/<branch>`), so history stays one commit per branch plus its merge. Don't squash or rebase merged branches.
- The PR title is the commit summary.
- For anything larger than a small fix, the description has these sections:
  - **Summary:** what and why, in a few sentences.
  - **Changes:** grouped bullets.
  - **Tests:** what was added, and the pass count. Confirm the reference answer (12 people, five optimal plans) still passes.
  - **How to verify:** runnable steps, for example the CLI command or the screens to click through, including screen widths to check for Angular work.
  - **Notes:** caveats, what wasn't tested, and decisions the reviewer should know about.
- Be honest in Notes. Say where a solver was not tested at scale, or what wasn't checked on a real phone.

## Tags

- Tag each milestone with semantic versioning on `main`: `v0.1.0` (domain and exhaustive solver), `v0.2.0` (smarter solvers, tie-breaks and API), `v0.3.0` (Angular app), `v1.0.0` (full tests and benchmarks).

## History hygiene

- Don't commit secrets, `.env` files, `node_modules`, raw BenchmarkDotNet artefacts or build output. `.gitignore` must stay in place.
- Don't rewrite history on shared branches.
- `main` must always build and run. CI (`.github/workflows/ci.yml`) builds and tests both the C# solution and the Angular app on every push and PR.
