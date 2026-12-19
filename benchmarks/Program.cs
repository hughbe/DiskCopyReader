using BenchmarkDotNet.Running;
using DiskCopyReader.Benchmarks;

BenchmarkRunner.Run<DiskCopyBenchmarks>(args: args);
