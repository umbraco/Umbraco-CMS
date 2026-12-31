namespace Umbraco.Cms.Core.PropertyEditors;

/// <summary>
/// Tracks the culture of the enclosing culture specific property value while block values are mapped to the editor.
/// </summary>
/// <remarks>
/// A nested block value held by a property that does not vary by culture is stored and read without a culture, but
/// it still lives inside the enclosing property value. Its culture variant contents must align to the culture of
/// that enclosing value, which the nested value editor cannot otherwise know from the culture it is read with.
/// </remarks>
internal static class BlockEditorEnclosingCulture
{
    private static readonly AsyncLocal<string?> _current = new();

    /// <summary>
    /// Gets the culture of the enclosing culture specific property value, or <c>null</c> when there is none.
    /// </summary>
    public static string? Current => _current.Value;

    /// <summary>
    /// Sets the culture of the enclosing culture specific property value until the returned scope is disposed.
    /// </summary>
    /// <param name="culture">The culture of the enclosing property value.</param>
    /// <returns>A scope that restores the previous enclosing culture when disposed.</returns>
    public static IDisposable Use(string? culture)
    {
        var previous = _current.Value;
        _current.Value = culture;
        return new Scope(previous);
    }

    private sealed class Scope : IDisposable
    {
        private readonly string? _previous;

        public Scope(string? previous) => _previous = previous;

        public void Dispose() => _current.Value = _previous;
    }
}
