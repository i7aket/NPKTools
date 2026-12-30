namespace SYT.NPKTools;

/// <summary>
/// What the library's builders share: a property can be set once, and setting it returns the builder for chaining.
/// </summary>
/// <typeparam name="TBuilder">The builder itself.</typeparam>
public abstract class BuilderBase<TBuilder> where TBuilder : BuilderBase<TBuilder>
{
    private protected BuilderBase()
    {
    }

    /// <summary>
    /// The names of the properties that have been set.
    /// </summary>
    private protected readonly HashSet<string> PropertiesSet = [];

    /// <summary>
    /// Sets a property, which can be done once.
    /// </summary>
    /// <typeparam name="T">The type of the property being set.</typeparam>
    /// <param name="field">The field behind the property.</param>
    /// <param name="value">The value to set.</param>
    /// <param name="propertyName">The name of the property, for the message when it is set again.</param>
    /// <returns>The builder, for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the property has already been set.</exception>
    private protected TBuilder SetValue<T>(ref T field, T value, string propertyName)
    {
        if (!PropertiesSet.Add(propertyName))
            throw new InvalidOperationException($"Property {propertyName} has already been set.");
        field = value;
        return (TBuilder)this;
    }
}
