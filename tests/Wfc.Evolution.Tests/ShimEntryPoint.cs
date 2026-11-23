// Compilado só no modo offline (UseXunitShim=true).
public static class ShimEntryPoint
{
    public static int Main(string[] args) => Xunit.ShimRunner.Run(typeof(ShimEntryPoint).Assembly, args);
}
