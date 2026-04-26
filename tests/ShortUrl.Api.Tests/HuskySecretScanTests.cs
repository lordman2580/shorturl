using System.Diagnostics;

namespace ShortUrl.Api.Tests;

/// <summary>
/// Verifies the pre-commit secret-scan hook correctly blocks tainted lines.
/// We exec the real script with bash + --stdin so the hook content is the
/// thing under test, not a re-implementation. On hosts without bash on PATH
/// (extremely rare — both Git-for-Windows and every Linux distro ship it)
/// we log + skip.
/// </summary>
public class HuskySecretScanTests
{
    [Fact]
    public async Task CleanInput_ExitsZero()
    {
        if (!TryFindBash(out var bash)) return;

        var (exit, _) = await RunScanAsync(
            bash,
            "var port = 5432;\n" +
            "Database = \"__SET_VIA_USER_SECRETS__\";\n");

        exit.Should().Be(0);
    }

    [Theory]
    [InlineData("password=\"hunter22ZZ\"")]
    [InlineData("api_key = \"AKIAABCDEFGHIJKLMNOP\"")]
    [InlineData("client_secret: \"abcd1234EFGH5678ijkl\"")]
    [InlineData("Authorization: Bearer eyJabcdefghij.eyJabcdefghij.signaturepart01")]
    public async Task TaintedInput_ExitsNonZero(string line)
    {
        if (!TryFindBash(out var bash)) return;

        var (exit, stdout) = await RunScanAsync(bash, line + "\n");

        exit.Should().NotBe(0, $"line should have triggered: {line}\noutput:\n{stdout}");
        stdout.Should().Contain("BLOCKED");
    }

    [Fact]
    public async Task PlaceholderLine_IsAllowed()
    {
        if (!TryFindBash(out var bash)) return;

        var (exit, _) = await RunScanAsync(bash,
            "Auth:GoogleClientSecret = \"__SET_VIA_USER_SECRETS__\"\n");

        exit.Should().Be(0);
    }

    private static bool TryFindBash(out string path)
    {
        var candidates = new[]
        {
            "/usr/bin/bash",
            "/bin/bash",
            "C:\\Program Files\\Git\\bin\\bash.exe",
            "C:\\Program Files\\Git\\usr\\bin\\bash.exe"
        };
        foreach (var c in candidates)
        {
            if (File.Exists(c)) { path = c; return true; }
        }
        path = string.Empty;
        Console.Error.WriteLine("[skip] bash not found on PATH; secret-scan integration test skipped.");
        return false;
    }

    private static async Task<(int ExitCode, string Stdout)> RunScanAsync(string bashPath, string stdin)
    {
        // Walk up from the test bin dir until we find the repo root containing .husky.
        var dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, ".husky")))
        {
            var parent = Path.GetDirectoryName(dir);
            if (parent is null || parent == dir)
            {
                throw new InvalidOperationException(".husky directory not found above test runtime.");
            }
            dir = parent;
        }
        var script = Path.Combine(dir, ".husky", "scripts", "scan-secrets.sh");

        var psi = new ProcessStartInfo(bashPath)
        {
            ArgumentList = { script, "--stdin" },
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = dir
        };
        using var proc = Process.Start(psi)!;
        await proc.StandardInput.WriteAsync(stdin);
        proc.StandardInput.Close();

        var stdout = await proc.StandardOutput.ReadToEndAsync();
        await proc.WaitForExitAsync();
        return (proc.ExitCode, stdout);
    }
}
