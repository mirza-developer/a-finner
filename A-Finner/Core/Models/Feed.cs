namespace A_Finner.Core.Models;

/// <summary>Hands out a list page by page, so the UI only materialises what is scrolled to.</summary>
public sealed class Feed<T>(IReadOnlyList<T> items, int pageSize = 30)
{
    private int _taken;

    public bool HasMore => _taken < items.Count;

    public IReadOnlyList<T> Next()
    {
        var page = items.Skip(_taken).Take(pageSize).ToList();
        _taken += page.Count;
        return page;
    }
}
