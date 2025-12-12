namespace GTDApp.Shared;

/// <summary>
/// Service for communicating page header information (title, subtitle)
/// from pages to the main layout.
/// </summary>
public interface IPageHeaderService
{
    string? Title { get; }
    string? Subtitle { get; }
    event Action? OnChange;
    void SetHeader(string? title, string? subtitle = null);
    void Clear();
}

public class PageHeaderService : IPageHeaderService
{
    public string? Title { get; private set; }
    public string? Subtitle { get; private set; }
    public event Action? OnChange;

    public void SetHeader(string? title, string? subtitle = null)
    {
        Title = title;
        Subtitle = subtitle;
        OnChange?.Invoke();
    }

    public void Clear()
    {
        Title = null;
        Subtitle = null;
        OnChange?.Invoke();
    }
}
