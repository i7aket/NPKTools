using Microsoft.JSInterop;
using SYT.NPKTools.Catalog;

namespace SYT.NPKTools.Blazor;

/// <summary>
/// What this browser keeps for a grower: the setup under the key the page gave, and beside it the list of their own
/// fertilizers, which outlives the setup.
/// </summary>
/// <remarks>
/// <para>
/// The list is under <c>{key}.fertilizers</c>, as the file somebody can download. When it is there it is the truth, and the
/// copy inside the setup is only for when it cannot be read.
/// </para>
/// <para>
/// A setup that is about to be converted, or that could not be read, is first copied to <c>{key}.backup</c>, and a list that
/// could not be read to <c>{key}.fertilizers.backup</c>. Without that copy nothing is written.
/// </para>
/// </remarks>
internal sealed class SetupStore(IJSObjectReference script, string key)
{
    private readonly string _listKey = key + ".fertilizers";
    private readonly Dictionary<string, string> _toCopy = [];

    // The list as it was when this page last read or wrote it, to tell what was changed here from what another tab did.
    private IReadOnlyList<FertilizerDefinition> _known = [];

    /// <summary>The grower's own fertilizers, as <see cref="Load"/> found them.</summary>
    public IReadOnlyList<FertilizerDefinition> Own { get; private set; } = [];

    /// <summary>What was stored in the place of the list, when it could not be read.</summary>
    public string? Unreadable { get; private set; }

    /// <summary>Reads the setup, with <see cref="Own"/> in it.</summary>
    /// <returns>The setup, or null when there is none.</returns>
    public async Task<CalculatorState?> Load()
    {
        string? draft = await Read(key);
        string? list = await Read(_listKey);
        CalculatorState? state = CalculatorState.FromJson(draft);
        FertilizerFile? file = list is null ? null : FertilizerCatalog.Read(list);
        bool usable = file is { HasErrors: false };

        _toCopy.Clear();
        if (draft is not null && (state is null || state.HadCustomSalts))
        {
            _toCopy[key + ".backup"] = draft;
        }

        Unreadable = file is null || usable ? null : list;
        if (Unreadable is not null)
        {
            _toCopy[_listKey + ".backup"] = Unreadable;
        }

        _known = usable ? file!.Items : [];
        if (state is null)
        {
            Own = _known;
            return null;
        }

        if (usable)
        {
            // A tab left open since before the list existed has gone on writing its salts into the setup.
            if (state.HadCustomSalts)
            {
                state.Fertilizers = OwnFertilizers.Beside(_known, state.Fertilizers, out Dictionary<string, string> ids);
                state.Salts = state.Salts?.ConvertAll(id => ids.GetValueOrDefault(id, id));
            }
            else
            {
                state.Fertilizers = _known;
            }
        }

        Own = state.Fertilizers;
        return state;
    }

    /// <summary>Writes the setup, and the list if it was changed here.</summary>
    /// <param name="state">The setup.</param>
    /// <returns>False when the browser did not take it.</returns>
    public async Task<bool> Save(CalculatorState state) =>
        await Copy(key + ".backup") && await SaveList(state.Fertilizers) && await Write(key, state.ToJson());

    /// <summary>
    /// Forgets the setup and the copy of an old one. The list stays, and what of it is only in the setup so far is written
    /// to it first.
    /// </summary>
    /// <param name="own">The grower's own fertilizers.</param>
    /// <returns>False when the browser did not take the list. Nothing is forgotten then.</returns>
    public async Task<bool> Forget(IReadOnlyList<FertilizerDefinition> own)
    {
        if (!await SaveList(own))
        {
            return false;
        }

        _toCopy.Remove(key + ".backup");
        await script.InvokeVoidAsync("clear", key);
        await script.InvokeVoidAsync("clear", key + ".backup");
        return true;
    }

    /// <summary>Whether the list, just as it is now, has been downloaded as a file.</summary>
    /// <param name="list">The text of the file.</param>
    public async Task<bool> IsDownloaded(string list) => await Read(_listKey + ".file") == OwnFertilizers.Hash(list);

    /// <summary>Remembers that the list has been downloaded.</summary>
    /// <param name="list">The text of the file.</param>
    public Task<bool> Downloaded(string list) => Write(_listKey + ".file", OwnFertilizers.Hash(list));

    private async Task<bool> SaveList(IReadOnlyList<FertilizerDefinition> own)
    {
        if (AreSame(own, _known))
        {
            return true;
        }

        if (!await Copy(_listKey + ".backup"))
        {
            return false;
        }

        string? list = await Read(_listKey);
        FertilizerFile? file = list is null ? null : FertilizerCatalog.Read(list);
        string merged;
        try
        {
            merged = FertilizerCatalog.Write(file is { HasErrors: false } ? Merge(own, file.Items) : own);
        }
        catch (ArgumentException)
        {
            // With what another tab has added there is too much for one list.
            return false;
        }

        if (!await Write(_listKey, merged))
        {
            return false;
        }

        _known = own;
        return true;
    }

    // Makes the copy, if there is one to make. It has to be there before anything is written over what it is a copy of.
    private async Task<bool> Copy(string to)
    {
        if (_toCopy.TryGetValue(to, out string? text))
        {
            if (!await Write(to, text))
            {
                return false;
            }

            _toCopy.Remove(to);
        }

        return true;
    }

    // Everything here, and what another tab has added, changed or removed since, unless it was changed here too.
    private List<FertilizerDefinition> Merge(IReadOnlyList<FertilizerDefinition> own, IReadOnlyList<FertilizerDefinition> stored)
    {
        List<FertilizerDefinition> merged = [];
        foreach (FertilizerDefinition mine in own)
        {
            bool untouched = _known.Any(known => OwnFertilizers.AreSame(known, mine));
            FertilizerDefinition? theirs = stored.FirstOrDefault(other => other.Id == mine.Id);
            if (!untouched || theirs is not null)
            {
                merged.Add(OwnFertilizers.Free(untouched ? theirs! : mine, merged));
            }
        }

        foreach (FertilizerDefinition added in stored.Where(other => !_known.Concat(own).Any(known => known.Id == other.Id)))
        {
            merged.Add(OwnFertilizers.Free(added, merged));
        }

        return merged;
    }

    private static bool AreSame(IReadOnlyList<FertilizerDefinition> one, IReadOnlyList<FertilizerDefinition> other) =>
        one.Count == other.Count && one.Zip(other).All(pair => OwnFertilizers.AreSame(pair.First, pair.Second));

    private async Task<string?> Read(string from) => await script.InvokeAsync<string?>("load", from);

    private async Task<bool> Write(string to, string text) => await script.InvokeAsync<bool>("save", to, text);
}
