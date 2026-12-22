using BenchmarkDotNet.Jobs;

namespace Heroes.StormReplayParser.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net10_0)]
public class StormReplayParserBenchmarks
{
    private readonly string _replaysFolder = "Replays";
    private readonly string _replayFile = "SilverCity1_85267.StormR";
    private readonly string _replayFile2 = "LostCavernNonSingleUnit1_76517.StormR";

    public StormReplayParserBenchmarks()
    {
    }

    // | Method                                 | Mean      | Error     | StdDev    | Median    | Gen0       | Gen1       | Gen2      | Allocated |
    // |--------------------------------------- |----------:|----------:|----------:|----------:|-----------:|-----------:|----------:|----------:|
    // | ParseReplay1                           |  56.59 ms |  1.118 ms |  1.773 ms |  56.59 ms |  2111.1111 |  2000.0000 |  666.6667 |  27.66 MB |
    // | ParseReplay1WithLicenseGen             |  56.87 ms |  1.121 ms |  1.873 ms |  57.91 ms |  2222.2222 |  2111.1111 |  666.6667 |  28.34 MB |
    // | ParseReplayNonSingleUnit               | 386.16 ms |  1.574 ms |  1.314 ms | 386.63 ms | 17000.0000 | 16000.0000 | 3000.0000 | 235.75 MB |
    // | ParseReplayNonSingleUnitWithLicenseGen | 380.29 ms |  6.761 ms |  9.478 ms | 382.03 ms | 17000.0000 | 16000.0000 | 3000.0000 | 236.24 MB |

    [Benchmark]
    public void ParseReplay1()
    {
        _ = StormReplay.Parse(Path.Join(_replaysFolder, _replayFile), new ParseOptions());
    }

    [Benchmark]
    public void ParseReplay1WithLicenseGen()
    {
        _ = StormReplay.Parse(Path.Join(_replaysFolder, _replayFile), new ParseOptions()
        {
             ShouldParseLicenseCatalog = true,
        });
    }

    [Benchmark]
    public void ParseReplayNonSingleUnit()
    {
        _ = StormReplay.Parse(Path.Join(_replaysFolder, _replayFile2), new ParseOptions());
    }

    [Benchmark]
    public void ParseReplayNonSingleUnitWithLicenseGen()
    {
        _ = StormReplay.Parse(Path.Join(_replaysFolder, _replayFile2), new ParseOptions()
        {
             ShouldParseLicenseCatalog = true,
        });
    }
}
