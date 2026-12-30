using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Ensurance.Tests;

/// <summary>Conteúdo do <c>.nupkg</c> gerado (task 2.4, design D17).</summary>
public sealed class PackageTests : IDisposable
{
    private readonly DirectoryInfo _output = Directory.CreateTempSubdirectory("ensurance-pack-");

    public void Dispose() => _output.Delete(recursive: true);

    [Fact]
    public async Task O_pacote_contem_o_analisador()
    {
        await Pack(_output.FullName);

        using var package = ZipFile.OpenRead(Assert.Single(_output.GetFiles("*.nupkg")).FullName);
        var entries = package.Entries.Select(static entry => entry.FullName).ToArray();

        Assert.Contains("lib/net10.0/Ensurance.dll", entries);
        Assert.Contains("analyzers/dotnet/cs/Ensurance.Analyzers.dll", entries);
    }

    // `--no-build` empacota o que o `dotnet test` acabou de compilar, sem disputar os arquivos com outra compilação.
    private static async Task Pack(string outputDirectory)
    {
        var configuration = typeof(PackageTests).Assembly
            .GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;

        using var process = Process.Start(new ProcessStartInfo(
            fileName: Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            arguments:
            [
                "pack", LibraryProject(), "--no-build", "--configuration", configuration,
                "--output", outputDirectory, "-nodeReuse:false",
            ])
        {
            RedirectStandardOutput = true,
        })!;

        var log = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();

        Assert.True(process.ExitCode == 0, log);
    }

    private static string LibraryProject([CallerFilePath] string thisFile = "")
        => Path.Combine(Path.GetDirectoryName(thisFile)!, "../../src/Ensurance/Ensurance.csproj");
}
