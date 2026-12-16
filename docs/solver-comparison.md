# Comparing the solvers

The project has five solvers: three that are guaranteed to find the best answer, and two rules of thumb that are not. This compares them on correctness, complexity and measured speed, and ends with which to use.

## At a glance

| Solver | Always optimal? | Finds every optimal plan? | Worst-case time | Memory | Reference problem | Stops being practical |
|---|---|---|---|---|---:|---|
| Branch and bound | Yes | Yes | Exponential in recipes | Small | 9.4 µs | Around 50 recipes |
| Exhaustive | Yes | Yes | Exponential in recipes | Small | 11.5 µs | Around 30 recipes |
| Dynamic programming | Yes | Yes | Exponential in ingredients | Large | 14.5 µs | Around 20 recipes (state limit) |
| Greedy, biggest dish | **No** (11 of 12) | No, one plan | Near linear | Small | 1.5 µs | Not a concern |
| Greedy, ratio | **No** (12 here, by luck) | No, one plan | Near linear | Small | 1.6 µs | Not a concern |

"Stops being practical" is where the solver starts failing generated problems with 6 ingredients and 12 of each in stock, given 10 seconds. It depends heavily on the problem. See [benchmarks.md](benchmarks.md) for how it was measured.

## How each one thinks

**Exhaustive** tries every combination of dish counts that the pantry can supply and keeps the best. There is nothing clever to get wrong, which is its value: it is the baseline the others are checked against.

**Branch and bound** walks the same tree of combinations, but before going down a branch it calculates an optimistic ceiling on how many people that branch could feed. If even the ceiling is below the best plan found so far, the whole branch is skipped.

**Dynamic programming** notices that different choices can leave the same stock behind. "What is the most I can feed with the remaining recipes and *this* stock?" has one answer however you got there, so it works it out once and remembers it.

**Greedy** ranks the dishes once, by people fed or by people fed per unit of ingredient, then cooks as many as it can of each in that order. It never reconsiders.

## Correctness

On the reference data, the three exact solvers find the same maximum of **12 people** and the same **five optimal plans**.

One worked example would not be much evidence, so agreement is checked three ways:

- **Unit tests** assert the reference answer, including all five plans.
- **Property-based tests** generate random problems and assert that the exact solvers agree on the maximum and on the full set of optimal plans, and that no solver ever beats that maximum.
- **The scaling benchmark** checks that exact solvers agree on the maximum whenever more than one of them finishes the same larger problem.

Every plan from every solver, greedy included, is also verified against the pantry before it is returned.

The exact solvers will refuse rather than give a partial answer: they stop with an error if more than 1,000 plans tie for best, and dynamic programming stops after 2,000,000 states.

### Why branch and bound is still exact

Skipping branches is only safe if the ceiling is never too low. For any one ingredient:

- the undecided recipes that use it can feed at most *(units left) × (their best people-per-unit ratio)*, and
- the undecided recipes that do not use it can each feed at most what they could if they had the pantry to themselves.

No real plan beats either part, so no real plan beats their sum. This holds for every ingredient, so the smallest of those sums is still a valid ceiling. A branch is skipped only when its ceiling is *strictly* below the best so far, so branches that could tie survive and no optimal plan is lost.

### Why greedy is not

Take 10 flour and two dishes:

- **Feast** feeds 7 and uses 6 flour
- **Supper** feeds 5 and uses 5 flour

Feast is the bigger dish *and* the better ratio, so both greedy rules cook it first. That leaves 4 flour, which is not enough for anything. They feed **7**. Two Suppers feed **10**.

To see it, from the repository root:

```bash
echo '{ "recipes": [
  { "name": "Feast",  "feeds": 7, "ingredients": { "Flour": 6 } },
  { "name": "Supper", "feeds": 5, "ingredients": { "Flour": 5 } } ] }' > /tmp/recipes.json
echo '{ "ingredients": { "Flour": 10 } }' > /tmp/pantry.json

for solver in greedy-biggest-dish greedy-ratio branch-and-bound; do
  dotnet run --project src/RecipeOptimiser.Cli -- \
    --recipes /tmp/recipes.json --pantry /tmp/pantry.json --solver $solver
done
```

So the ratio rule reaching 12 on the reference data proves nothing about the rule. A greedy answer looks the same whether it is right or wrong.

## Complexity

For `n` recipes and `m` ingredients, where recipe `i` can be cooked at most `uᵢ` times and ingredient `j` has `bⱼ` units in stock:

| Solver | Worst-case time | Working memory (excluding the plans returned) | What makes it slow |
|---|---|---|---|
| Exhaustive | `O(m · ∏(uᵢ + 1))` | `O(n + m)` | More recipes, more stock: both grow the product |
| Branch and bound | `O(n · m · ∏(uᵢ + 1))` | `O(n · m)` | The same, when the ceiling is too loose to skip much. Each step also costs more, to calculate the ceiling |
| Dynamic programming | `O(n · m · (u + 1) · ∏(bⱼ + 1))`, with `u` the largest `uᵢ` | `O(n · ∏(bⱼ + 1))` | More ingredients and more stock: both grow the number of distinct states |
| Greedy | `O(n log n + n · m)` | `O(n + m)` | Nothing in practice: one sort and one pass |

Branch and bound has a *worse* worst case than exhaustive search and is much faster in practice. The bound costs a little at every step and usually removes almost all of the steps.

## Measured speed

BenchmarkDotNet, mean time per solve on an Apple M4 Pro:

| Solver | Reference | 15 recipes | 30 ingredients | Stock of 80 |
|---|---:|---:|---:|---:|
| Branch and bound | **9.4 µs** | **217 µs** | **102 µs** | **1.0 ms** |
| Exhaustive | 11.5 µs | 21.8 ms | 11.6 ms | 55.0 ms |
| Dynamic programming | 14.5 µs | 54.5 ms | 19.0 ms | 18.5 ms |
| Greedy, biggest dish | 1.5 µs | 2.1 µs | 2.9 µs | 1.4 µs |
| Greedy, ratio | 1.6 µs | 2.3 µs | 2.9 µs | 1.4 µs |

(Bold is the fastest *exact* solver.)

Three things stand out:

1. **On the reference problem it does not matter.** Branch and bound takes 52 steps against 569 for exhaustive search, but both finish in about 10 µs. The problem is too small for cleverness to pay.
2. **Pruning beats remembering on these problems.** On the 15-recipe problem branch and bound is about 100 times faster than exhaustive search and 250 times faster than dynamic programming, and allocates 8 KB against dynamic programming's 84 MB.
3. **Dynamic programming is not uniformly worse than exhaustive search.** It loses when there are many recipes and wins when there is a lot of stock (18.5 ms against 55 ms), because large stock is where different choices start leaving the same amounts behind.

## Which to use

- **Branch and bound, by default.** It is exact, the fastest exact solver on every problem benchmarked, light on memory, and scales the furthest. It is the default in the API, the CLI and the app.
- **Exhaustive, to check another solver.** It is the easiest to believe, and fine for small problems.
- **Dynamic programming, as an independent second opinion.** It reaches the answer by a very different route, so its agreement with the other two is meaningful. It is a poor choice for large inputs as implemented here.
- **Greedy, only when an approximate answer is acceptable.** Never to claim a maximum.

## Limits of this comparison

- The larger problems are randomly generated, with two to four ingredients per recipe. Problems with a different structure could rank the exact solvers differently.
- The breaking points come from five problems per size and one machine. They are orders of magnitude, not thresholds.
- Branch and bound is exponential too. A tighter bound, such as the LP relaxation solved with a simplex method, would be the next step for larger problems; it is not implemented.
