#!/usr/bin/env bash
# Installs freshly packed packages outside the repository: into an empty .NET 10 console app that solves a recipe, and
# into every sample, which is then published, opened in Chrome and used.
# Usage: dotnet pack -c Release -o nupkgs && bash scripts/package-smoke.sh nupkgs
# Needs Node 24, Python 3 and Chrome. Where they go by other names: CHROME=/path/to/chrome PYTHON=python bash ...
set -euo pipefail

feed=$(cd "${1:?usage: package-smoke.sh <directory with .nupkg files>}" && pwd)
fail() { echo "error: $1" >&2; exit 1; }

repo=$(cd "$(dirname "$0")/.." && pwd)

# Exactly the three packages: a project that becomes one by accident is found here and not on NuGet.
version=$(basename "$feed"/SYT.NPKTools.DependencyInjection.*.nupkg .nupkg)
version=${version#SYT.NPKTools.DependencyInjection.}
blazor=$(basename "$feed"/SYT.NPKTools.Blazor.*.nupkg .nupkg)
actual=$(cd "$feed" && LC_ALL=C ls -- *.nupkg)
expected=$(printf '%s\n' "SYT.NPKTools.$version.nupkg" "SYT.NPKTools.DependencyInjection.$version.nupkg" "$blazor.nupkg" | LC_ALL=C sort)
[ "$actual" = "$expected" ] || fail "expected exactly the three packages, found: $actual"

# The dependency floor consumers see.
unzip -p "$feed/SYT.NPKTools.DependencyInjection.$version.nupkg" '*.nuspec' \
  | grep -q 'id="Microsoft.Extensions.DependencyInjection.Abstractions" version="10.0.0"' \
  || fail "the DI package no longer depends on Microsoft.Extensions.DependencyInjection.Abstractions 10.0.0"

# What an application gets from the components: these versions, and no files of ours copied into it.
nuspec=$(unzip -p "$feed/$blazor.nupkg" '*.nuspec')
for dependency in "SYT.NPKTools\" version=\"$version" 'Microsoft.AspNetCore.Components.Web" version="10.0.0'; do
  grep -qF "id=\"$dependency\"" <<< "$nuspec" || fail "$blazor does not depend on $dependency"
done
! grep -q '<contentFiles>' <<< "$nuspec" || fail "$blazor copies files into the application"

app=$(mktemp -d)
trap 'kill $(jobs -p) 2> /dev/null || true; wait; rm -rf "$app" || true' EXIT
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

cp -r "$repo/samples" "$app/samples"
mkdir "$app/console"
cd "$app/console"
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

cd "$app/samples"
for sample in Server WebAssembly StaticSsr; do
  dotnet publish "$sample" --configuration Release --output "$app/$sample" -p:TreatWarningsAsErrors=true
done

(cd "$app/Server" && exec dotnet Server.dll --urls http://127.0.0.1:5201 --Logging:LogLevel:Default=Warning) &
"${PYTHON:-python3}" "$repo/scripts/serve.py" "$app/WebAssembly/wwwroot" 5202 2> /dev/null &
(cd "$app/StaticSsr" && exec dotnet StaticSsr.dll --urls http://127.0.0.1:5203 --Logging:LogLevel:Default=Warning) &
# No sandbox: a build machine may forbid it, and the only pages opened are the three above.
"${CHROME:-google-chrome}" --headless=new --no-sandbox --disable-gpu --no-first-run --remote-debugging-port=9222 \
  --user-data-dir="$app/chrome" about:blank 2> /dev/null &

node "$repo/scripts/samples-check.mjs" || fail "a sample does not work"
echo "ok: $blazor works in every sample"
