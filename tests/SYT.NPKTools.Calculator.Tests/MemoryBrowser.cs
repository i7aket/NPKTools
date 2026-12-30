using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// A browser as far as storage.js needs one: it remembers what is stored, from one page to the next, and where the cursor
/// was put.
/// </summary>
internal sealed class MemoryBrowser : IJSRuntime, IJSObjectReference
{
    /// <summary>What local storage holds.</summary>
    public Dictionary<string, string> Stored { get; } = [];

    /// <summary>The keys in the order they were written.</summary>
    public List<string> Written { get; } = [];

    /// <summary>Says for a key whether there is no room for it.</summary>
    public Func<string, bool> Refuses { get; set; } = _ => false;

    /// <summary>What it waits for before it answers anything, the way it fetches a script first.</summary>
    public Task Answers { get; set; } = Task.CompletedTask;

    /// <summary>The element the cursor was last put in, by the id Blazor has for it.</summary>
    public string? Focused { get; private set; }

    public async ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TValue>(
        string identifier, object?[]? args)
    {
        await Answers;
        object? result = null;
        switch (identifier)
        {
            case "import":
            case "watch":
                result = this;
                break;
            case "load":
                result = Stored.GetValueOrDefault((string)args![0]!);
                break;
            case "save":
                string key = (string)args![0]!;
                result = !Refuses(key);
                if (!Refuses(key))
                {
                    Stored[key] = (string)args[1]!;
                    Written.Add(key);
                }

                break;
            case "clear":
                Stored.Remove((string)args![0]!);
                break;
            case "Blazor._internal.domWrapper.focus":
                Focused = ((ElementReference)args![0]!).Id;
                break;
        }

        return result is null ? default! : (TValue)result;
    }

    public ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TValue>(
        string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
