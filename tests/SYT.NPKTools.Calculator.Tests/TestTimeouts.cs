using System.Runtime.CompilerServices;
using Bunit;

namespace SYT.NPKTools.Calculator.Tests;

internal static class TestTimeouts
{
    /// <summary>
    /// bUnit gives a pending JS call one second and then throws. A slow CI runner needs longer than that to render and
    /// edit while the draft is still being read.
    /// </summary>
    [ModuleInitializer]
    internal static void Raise() => BunitContext.DefaultWaitTimeout = TimeSpan.FromSeconds(30);
}
