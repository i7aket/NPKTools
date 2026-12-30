#:project ../web/SYT.NPKTools.Calculator/SYT.NPKTools.Calculator.csproj
#:property PublishAot=false

// Writes the pages that other sites show in a frame: <site>/embed/v1/<language>/index.html, each with a recipe that is there
// before anything of .NET is loaded. Run by build-site.mjs, which has put the index.html of the application in <site>.
//
//   dotnet run scripts/embed-pages.cs -- <site>

using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SYT.NPKTools.Blazor.Localisation;
using SYT.NPKTools.Calculator.Embed;

string site = args[0];
string application = File.ReadAllText(Path.Combine(site, "index.html"));
string Found(string pattern) => Regex.Match(application, pattern) is { Success: true } match
    ? match.Groups[1].Value
    : throw new InvalidOperationException($"There is no {pattern} in index.html.");

string root = Found("<base href=\"([^\"]+)\"");
string importMap = Found("<script type=\"importmap\">([^<]+)</script>");
string runtime = Found("<script src=\"(_framework/blazor[^\"]+)\"");

// Where frame.js finds the language that the page around it asks for.
string languages = string.Join("\n    ", Language.All.Select(l => $"""<link rel="alternate" hreflang="{l.Tag}" href="embed/v1/{l.Tag}/" />"""));

await using ServiceProvider services = new ServiceCollection().BuildServiceProvider();
await using HtmlRenderer renderer = new(services, NullLoggerFactory.Instance);

foreach (Language language in Language.All)
{
    Translations t = new();
    t.Use(language);

    string body = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<EmbedExample>(
        ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(EmbedExample.Tag)] = language.Tag }))).ToHtmlString());

    // The renderer writes every letter that is not Latin as eight characters. The page is UTF-8 and has no need of that.
    body = Regex.Replace(body, "&#x([0-9A-F]+);", match =>
        int.Parse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture) is var letter and >= 0xA0
            ? char.ConvertFromUtf32(letter)
            : match.Value);

    string page = $"""
        <!DOCTYPE html>
        <html lang="{language.Tag}" data-runtime="{runtime}">

        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            <meta name="robots" content="noindex" />
            <title>NPKTools</title>
            <base href="{root}" />
            {languages}
            <link rel="stylesheet" href="app.css" />
            <link rel="stylesheet" href="_content/SYT.NPKTools.Blazor/npktools.css" />
            <link rel="icon" type="image/png" href="favicon.png" />
            <script type="importmap">{importMap}</script>
            <script src="embed/v1/frame.js"></script>
        </head>

        <body class="embed">
            <div id="blazor-error-ui" role="alert">
                {t["embed.failed"]}
                <button type="button" class="reload">{t["embed.again"]}</button>
            </div>
            <div id="app">{body}</div>
        </body>

        </html>

        """;

    string directory = Path.Combine(site, "embed", "v1", language.Tag);
    Directory.CreateDirectory(directory);
    File.WriteAllText(Path.Combine(directory, "index.html"), page.ReplaceLineEndings("\n"));

    // The address without a language, which a frame written by hand starts from.
    if (language == Language.Default)
    {
        File.Copy(Path.Combine(directory, "index.html"), Path.Combine(site, "embed", "v1", "index.html"), overwrite: true);
    }
}
