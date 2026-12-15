using System.Globalization;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.Cli;

/// <summary>Formats a result for the terminal.</summary>
internal static class Report
{
    public static void Write(
        TextWriter output,
        MealProblem problem,
        OptimisationOutcome outcome,
        IMealPlanSolver solver,
        ITieBreakRule tieBreak,
        bool listAll)
    {
        output.WriteLine(outcome.Explanation.Text);
        output.WriteLine();
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Solved by {solver.Name} in {outcome.SolveTime.TotalMilliseconds:0.##} ms ({outcome.NodesVisited} steps). Tie-break: {tieBreak.Name}."));

        if (!listAll)
        {
            return;
        }

        output.WriteLine();

        if (!outcome.IsOptimal)
        {
            output.WriteLine($"{solver.Name} is not exact and finds one plan only, so there is no list of optimal plans.");
            return;
        }

        output.WriteLine(
            $"All {outcome.Plans.Length} optimal plan{(outcome.Plans.Length == 1 ? string.Empty : "s")}, preferred first:");

        for (var i = 0; i < outcome.Plans.Length; i++)
        {
            output.WriteLine($"{i + 1,3}. {Describe(problem, outcome.Plans[i])}");
        }
    }

    private static string Describe(MealProblem problem, PlanEvaluation plan)
    {
        var dishes = problem.Recipes
            .Where(r => plan.Plan.CountOf(r.Name) > 0)
            .Select(r => $"{plan.Plan.CountOf(r.Name)} × {r.Name}");

        var leftover = plan.Ingredients.Sum(i => i.Leftover);

        return dishes.Any()
            ? $"{string.Join(", ", dishes)} ({leftover} unit{(leftover == 1 ? string.Empty : "s")} left over)"
            : "nothing";
    }
}
