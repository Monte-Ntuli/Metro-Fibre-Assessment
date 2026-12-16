# Solver benchmarks

How fast each solver is, and how far each exact solver scales before it stops being practical.

## In short

- On the reference problem every solver answers in under 15 µs. The choice makes no practical difference.
- **Branch and bound is the right default.** It is the fastest exact solver on every problem benchmarked here, uses very little memory, and scales the furthest on every axis where a limit was reached.
- **Exhaustive search** stops being practical at around 30 recipes, or a stock of about 160 with just 6 recipes.
- **Dynamic programming** runs out of memory budget before the others run out of time: it hits its 2,000,000-state limit from about 20 recipes, or a stock of about 160.
- **Branch and bound is still exponential.** It starts missing the 10 s limit at 50 recipes, and on some problems with very large stock.
- **Greedy** takes 1 to 3 µs throughout, but its answer can be wrong, so its speed is not comparable with the exact solvers'.

## Machine

| | |
|---|---|
| CPU | Apple M4 Pro, 12 cores, Arm64 |
| Memory | 24 GB |
| OS | macOS Tahoe 26.6.2 |
| Runtime | .NET 10.0.12 (SDK 10.0.401), Release build |
| Tooling | BenchmarkDotNet 0.15.8, default job |

Absolute times will differ on other hardware. The ratios between solvers, and the shape of the growth, are the useful part.

## Timings

Measured with BenchmarkDotNet. Each larger problem grows one dimension, and is sized so that every exact solver still finishes. "Solve" includes verifying the returned plans, as it does in the API.

Mean time per solve:

| Solver | Reference (6 recipes, 7 ingredients) | 15 recipes (6 ingredients, stock 12) | 30 ingredients (10 recipes, stock 12) | Stock of 80 (6 recipes, 4 ingredients) |
|---|---:|---:|---:|---:|
| Branch and bound | 9.4 µs | 217 µs | 102 µs | 1.0 ms |
| Exhaustive | 11.5 µs | 21.8 ms | 11.6 ms | 55.0 ms |
| Dynamic programming | 14.5 µs | 54.5 ms | 19.0 ms | 18.5 ms |
| Greedy, biggest dish | 1.5 µs | 2.1 µs | 2.9 µs | 1.4 µs |
| Greedy, ratio | 1.6 µs | 2.3 µs | 2.9 µs | 1.4 µs |

Memory allocated per solve:

| Solver | Reference | 15 recipes | 30 ingredients | Stock of 80 |
|---|---:|---:|---:|---:|
| Branch and bound | 17 KB | 8 KB | 11 KB | 10 KB |
| Exhaustive | 17 KB | 12 KB | 15 KB | 10 KB |
| Dynamic programming | 40 KB | 84 MB | 41 MB | 20 MB |
| Greedy, biggest dish | 5 KB | 7 KB | 9 KB | 5 KB |
| Greedy, ratio | 5 KB | 7 KB | 10 KB | 5 KB |

On the reference problem the three exact solvers are within 5 µs of each other: it is too small for pruning or memoisation to matter. The differences appear as soon as the problem grows.

## Where each solver stops

Each cell is five generated problems of that size, each given 10 seconds (the API's time limit). The time is the median of the problems that finished, so **a time next to failures flatters the solver**: the hardest problems are the ones missing from it.

- `timed out`: did not finish in 10 s.
- `state limit`: dynamic programming needed more than 2,000,000 remembered states.
- `not run`: the solver failed all five problems at a smaller size, so larger ones were skipped.

These are single timed runs after a warm-up, not BenchmarkDotNet measurements. They are for finding orders of magnitude and breaking points. Whenever two exact solvers finished the same problem, the run also checked that they found the same maximum.

### More recipes

6 ingredients, 12 of each in stock.

| Recipes | Branch and bound | Dynamic programming | Exhaustive |
|---:|---:|---:|---:|
| 6 | 59 µs | 125 µs | 93 µs |
| 10 | 177 µs | 3 ms | 1 ms |
| 15 | 2 ms | 21 ms | 14 ms |
| 20 | 3 ms | 226 ms (3 state limit) | 161 ms |
| 25 | 16 ms | 5 state limit | 680 ms |
| 30 | 12 ms | not run | 2.4 s (2 timed out) |
| 40 | 185 ms | not run | 5 timed out |
| 50 | 1.6 s (1 timed out) | not run | not run |
| 60 | 4.7 s (2 timed out) | not run | not run |

Each recipe multiplies the number of combinations, which is what stops exhaustive search. Pruning removes most of them, so branch and bound gets about twice as far.

### More ingredients

10 recipes, 12 of each in stock.

| Ingredients | Branch and bound | Dynamic programming | Exhaustive |
|---:|---:|---:|---:|
| 3 | 28 µs | 164 µs | 105 µs |
| 4 | 23 µs | 350 µs | 143 µs |
| 6 | 40 µs | 445 µs | 209 µs |
| 8 | 82 µs | 2 ms | 1 ms |
| 10 | 98 µs | 5 ms | 3 ms |
| 15 | 126 µs | 8 ms | 5 ms |
| 20 | 207 µs | 8 ms | 6 ms |
| 30 | 132 µs | 16 ms | 12 ms |

This is the mildest axis. Each generated recipe still uses only two to four ingredients, so with more ingredients the recipes compete less and each has fewer tight limits, but the number of recipes to decide stays at 10. Nothing came close to failing.

### Bigger quantities

6 recipes, 4 ingredients.

| Stock of each | Branch and bound | Dynamic programming | Exhaustive |
|---:|---:|---:|---:|
| 10 | 8 µs | 23 µs | 11 µs |
| 20 | 10 µs | 104 µs | 83 µs |
| 40 | 26 µs | 1 ms | 2 ms |
| 80 | 78 µs | 19 ms | 54 ms |
| 160 | 252 µs | 481 ms (2 state limit) | 2.7 s |
| 320 | 870 µs | 5 state limit | 5 timed out |
| 640 | 3 ms | not run | not run |
| 2,560 | 53 ms (1 timed out) | not run | not run |
| 10,240 | 54 ms (2 timed out) | not run | not run |
| 40,960 | 853 ms (3 timed out) | not run | not run |

More stock raises how many times every recipe can be cooked, so there are more counts to try and more distinct stock levels to remember. This is what hurts dynamic programming most. Branch and bound holds on for much longer, but at large stock it becomes unpredictable: some problems finish in milliseconds and others not at all.

## Running them

From the repository root:

```bash
# Where each solver stops. About 5 minutes.
dotnet run -c Release --project benchmarks/RecipeOptimiser.Benchmarks -- scale

# Precise timings and allocations with BenchmarkDotNet. About 6 minutes.
dotnet run -c Release --project benchmarks/RecipeOptimiser.Benchmarks -- --filter '*SolverBenchmarks*'
```

The generated problems come from fixed seeds (`ProblemGenerator.cs`), so a rerun solves the same problems. Close other heavy programs first.
