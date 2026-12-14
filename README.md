# Recipe Optimiser

Decides which meals to cook from a limited set of ingredients so that as many people as possible are fed. A C# .NET API with an Angular frontend. The full specification is in [10-recipe-optimiser.md](10-recipe-optimiser.md).

> Work in progress: the solution is set up, but no features are implemented yet.

## The problem

This is a multi-dimensional bounded knapsack, a type of integer linear program:

    maximise    Σ fᵢ xᵢ
    subject to  Σ aᵢⱼ xᵢ ≤ bⱼ   for every ingredient j
                xᵢ ≥ 0, xᵢ an integer

where `xᵢ` is the number of recipe *i* made, `fᵢ` the people it feeds, `aᵢⱼ` the amount of ingredient *j* it uses and `bⱼ` the amount of ingredient *j* available.

## Reference answer and ties

On the reference data the maximum is **12 people**, reached by five different combinations. How ties are broken will be documented with the tie-break rules.

## Solvers

To be written: how each solver works and how they compare.

## Prerequisites

- .NET SDK 10
- Node.js 22.22.3+, 24.15+ or 26+, with npm

## Running

API (http://localhost:5183):

    dotnet run --project src/RecipeOptimiser.Api

CLI:

    dotnet run --project src/RecipeOptimiser.Cli

Angular app (http://localhost:4200):

    cd web
    npm ci
    npm start

## Testing

    dotnet test

    cd web
    npm test -- --watch=false

## Layout

    src/          Domain, Solvers, Api, Cli
    tests/        UnitTests, PropertyTests, IntegrationTests
    benchmarks/   solver benchmarks
    web/          Angular app

## Assumptions, trade-offs and limitations

- Recipes can be made any whole number of times, including zero.
- Ingredients can't be substituted or split.
- Every person eats exactly one portion.
- No authentication.
