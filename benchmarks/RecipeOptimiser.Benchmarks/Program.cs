using BenchmarkDotNet.Running;
using RecipeOptimiser.Benchmarks;

// "scale" finds where each solver stops being practical. Anything else goes to BenchmarkDotNet.
if (args is ["scale"])
{
    return ScalingRun.Run();
}

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
return 0;
