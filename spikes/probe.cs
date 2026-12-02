// S0 exit check: proves the variant switch works by printing the compile-time variant and the IngestionPipeline API shape it resolved.
//   ./run.ps1 probe.cs -Variant <v0|port|v7488|v7454|v7904>
#:package Microsoft.Extensions.DataIngestion@$(Medi)
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);MEDI001;EXTEXP0019;MEDE0001
#:property DefineConstants=$(DefineConstants);VARIANT_$(Variant.ToUpperInvariant())

using Microsoft.Extensions.DataIngestion;

#if VARIANT_V0
Type pipeline = typeof(IngestionPipeline<>); // Preview 1 shape: generic over the chunk type
#else
Type pipeline = typeof(IngestionPipeline);
#endif
Console.WriteLine($"variant: {Environment.GetEnvironmentVariable("SPIKE_VARIANT")} -> {pipeline.Assembly.GetName().Name} {pipeline.Assembly.GetName().Version}");
Console.WriteLine($"{pipeline.Name} constructors:");
foreach (var c in pipeline.GetConstructors())
    Console.WriteLine("  (" + string.Join(", ", c.GetParameters().Select(p => Pretty(p.ParameterType))) + ")");
Console.WriteLine($"{pipeline.Name}.ProcessAsync overloads:");
foreach (var m in pipeline.GetMethods().Where(m => m.Name == "ProcessAsync"))
    Console.WriteLine($"  {Pretty(m.ReturnType)} ({string.Join(", ", m.GetParameters().Select(p => Pretty(p.ParameterType)))})");

static string Pretty(Type t) => t.IsGenericType
    ? $"{t.Name.Split('`')[0]}<{string.Join(", ", t.GetGenericArguments().Select(Pretty))}>"
    : t.Name;