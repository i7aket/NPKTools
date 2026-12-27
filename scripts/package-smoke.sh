#!/usr/bin/env bash
# Installs freshly packed packages into an empty .NET 10 console app, outside the repository, and solves
# a recipe with them. Usage: dotnet pack -c Release -o nupkgs && bash scripts/package-smoke.sh nupkgs
set -euo pipefail

feed=$(cd "${1:?usage: package-smoke.sh <directory with .nupkg files>}" && pwd)
fail() { echo "error: $1" >&2; exit 1; }

# Exactly the two libraries. A release pushes whatever is in this directory, and cannot be undone.
version=$(basename "$feed"/SYT.NPKTools.DependencyInjection.*.nupkg .nupkg)
version=${version#SYT.NPKTools.DependencyInjection.}
actual=$(cd "$feed" && LC_ALL=C ls -- *.nupkg)
expected=$(printf '%s\n' "SYT.NPKTools.$version.nupkg" "SYT.NPKTools.DependencyInjection.$version.nupkg" | LC_ALL=C sort)
[ "$actual" = "$expected" ] || fail "expected exactly the two packages, found: $actual"

# The dependency floor consumers see.
unzip -p "$feed/SYT.NPKTools.DependencyInjection.$version.nupkg" '*.nuspec' \
  | grep -q 'id="Microsoft.Extensions.DependencyInjection.Abstractions" version="10.0.0"' \
  || fail "the DI package no longer depends on Microsoft.Extensions.DependencyInjection.Abstractions 10.0.0"

app=$(mktemp -d)
trap 'rm -rf "$app"' EXIT
# On Windows, dotnet needs C:/... where Git Bash has /c/...
if command -v cygpath > /dev/null; then feed=$(cygpath -m "$feed"); app=$(cygpath -m "$app"); fi

# A private cache and a source mapping: otherwise a published or cached package with the same version
# number could be tested instead of the one just built.
export NUGET_PACKAGES="$app/packages"
cat > "$app/nuget.config" <<XML
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="local"><package pattern="SYT.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
XML

cd "$app"
dotnet new console --name Smoke --framework net10.0 --output . --no-restore
dotnet add package SYT.NPKTools --version "$version"
dotnet add package SYT.NPKTools.DependencyInjection --version "$version"
dotnet add package Microsoft.Extensions.DependencyInjection --version 10.0.0

cat > Program.cs <<'CS'
using Microsoft.Extensions.DependencyInjection;
using SYT.NPKTools;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Optimization;

using ServiceProvider provider = new ServiceCollection().AddNpkTools().BuildServiceProvider();

FertilizerSolutions result = provider.GetRequiredService<IFertilizerOptimizationService>()
    .FindSolutions(provider.GetRequiredService<IPpmTargetParser>().Parse("N=150 P=50 K=200 Ca=100 Mg=50 L=100"));

Console.WriteLine($"{result.Macro.Count()} macro recipes");
return result.Macro.Any() ? 0 : 1;
CS

dotnet run -p:TreatWarningsAsErrors=true || fail "the installed packages did not produce a recipe"
echo "ok: SYT.NPKTools $version installs and runs"
