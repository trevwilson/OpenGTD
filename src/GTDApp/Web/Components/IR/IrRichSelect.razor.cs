using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace GTDApp.Web.Components.IR;

public partial class IrRichSelect<TItem, TValue> : ComponentBase
{
    private ElementReference _wrapperRef;
    private ElementReference _searchInputRef;
    private bool _isOpen;
    private string _filterText = string.Empty;
    private int _highlightedIndex;
    private bool _preventKeyDefault;
    private List<TItem> _filteredItems = new();
    private TItem? _selectedItem;
    private bool _shouldFlipUp;

    private const int DropdownHeight = 300; // Approximate max height of dropdown

    [Parameter, EditorRequired]
    public IReadOnlyList<TItem> Items { get; set; } = Array.Empty<TItem>();

    [Parameter]
    public TValue? Value { get; set; }

    [Parameter]
    public EventCallback<TValue?> ValueChanged { get; set; }

    /// <summary>
    /// Function to extract display text from item.
    /// </summary>
    [Parameter]
    public Func<TItem, string>? TextField { get; set; }

    /// <summary>
    /// Function to extract the value from item (for binding).
    /// </summary>
    [Parameter]
    public Func<TItem, TValue>? ValueField { get; set; }

    /// <summary>
    /// Function to extract filterable text from item. Defaults to TextField if not set.
    /// </summary>
    [Parameter]
    public Func<TItem, string>? FilterField { get; set; }

    [Parameter]
    public string Placeholder { get; set; } = "Select...";

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public bool ShowSearch { get; set; } = true;

    [Parameter]
    public bool AllowNull { get; set; } = true;

    [Parameter]
    public string NullOptionText { get; set; } = "(None)";

    /// <summary>
    /// Template for rendering each item in the dropdown.
    /// </summary>
    [Parameter]
    public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>
    /// Template for rendering the selected item in the trigger button.
    /// </summary>
    [Parameter]
    public RenderFragment<TItem>? SelectedTemplate { get; set; }

    /// <summary>
    /// Template for empty state when no items match filter.
    /// </summary>
    [Parameter]
    public RenderFragment? EmptyTemplate { get; set; }

    /// <summary>
    /// Event fired when dropdown opens.
    /// </summary>
    [Parameter]
    public EventCallback OnOpen { get; set; }

    /// <summary>
    /// Event fired when dropdown closes.
    /// </summary>
    [Parameter]
    public EventCallback OnClose { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    protected override void OnParametersSet()
    {
        UpdateSelectedItem();
        if (!_isOpen)
        {
            UpdateFilteredItems();
        }
    }

    private void UpdateSelectedItem()
    {
        if (Value is null || ValueField is null)
        {
            _selectedItem = default;
            return;
        }

        _selectedItem = Items.FirstOrDefault(item =>
            EqualityComparer<TValue>.Default.Equals(ValueField(item), Value));
    }

    private void UpdateFilteredItems()
    {
        if (string.IsNullOrWhiteSpace(this._filterText))
        {
            _filteredItems = Items.ToList();
            return;
        }

        var filterFunc = FilterField ?? TextField;

        if (filterFunc is null)
        {
            _filteredItems = Items
                .Where(item => item?.ToString()?.Contains(_filterText, StringComparison.OrdinalIgnoreCase) == true)
                .ToList();
        }
        else
        {
            _filteredItems = Items
                .Where(item => filterFunc(item).Contains(_filterText, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }

    public async Task Open()
    {
        if (Disabled || _isOpen) return;

        _isOpen = true;
        _filterText = string.Empty;
        UpdateFilteredItems();

        // Set initial highlight to current selection or first item
        _highlightedIndex = AllowNull ? -1 : 0;
        if (Value is not null && ValueField is not null)
        {
            var selectedIndex = _filteredItems.FindIndex(item =>
                EqualityComparer<TValue>.Default.Equals(ValueField(item), Value));
            if (selectedIndex >= 0)
            {
                _highlightedIndex = selectedIndex;
            }
        }

        // Check if dropdown should flip up
        try
        {
            _shouldFlipUp = await JS.InvokeAsync<bool>(
                "DropdownPosition.shouldFlipUp",
                _wrapperRef,
                DropdownHeight);
        }
        catch
        {
            _shouldFlipUp = false;
        }

        await OnOpen.InvokeAsync();
        StateHasChanged();

        // Focus search input after render
        await Task.Yield();
        if (ShowSearch)
        {
            await FocusSearchInput();
        }
    }

    public async Task Close()
    {
        if (!_isOpen) return;

        _isOpen = false;
        _filterText = string.Empty;
        _highlightedIndex = 0;
        _shouldFlipUp = false;
        await OnClose.InvokeAsync();
        StateHasChanged();
    }

    public async Task Toggle()
    {
        if (_isOpen)
            await Close();
        else
            await Open();
    }

    private async Task FocusSearchInput()
    {
        try
        {
            await JS.InvokeVoidAsync("eval",
                "document.querySelector('.ir-rich-select-open .ir-rich-select-search-input')?.focus()");
        }
        catch { /* Ignore if element not found */ }
    }

    private void HandleFilterInput(ChangeEventArgs e)
    {
        _filterText = e.Value?.ToString() ?? string.Empty;
        UpdateFilteredItems();
        // When filtering, select first match (not "None") so Enter immediately selects it
        _highlightedIndex = _filteredItems.Count > 0 ? 0 : (AllowNull ? -1 : 0);
    }

    private void HandleTriggerKeyDown(KeyboardEventArgs e)
    {
        switch (e.Key)
        {
            case "Enter":
            case " ":
            case "ArrowDown":
            case "ArrowUp":
                _ = Open();
                break;
        }
    }

    private async Task HandleDropdownKeyDown(KeyboardEventArgs e)
    {
        _preventKeyDefault = false;

        var maxIndex = _filteredItems.Count - 1;
        var minIndex = AllowNull ? -1 : 0;

        switch (e.Key)
        {
            case "ArrowDown":
                _preventKeyDefault = true;
                _highlightedIndex = _highlightedIndex >= maxIndex ? minIndex : _highlightedIndex + 1;
                break;

            case "ArrowUp":
                _preventKeyDefault = true;
                _highlightedIndex = _highlightedIndex <= minIndex ? maxIndex : _highlightedIndex - 1;
                break;

            case "Home":
                _preventKeyDefault = true;
                _highlightedIndex = minIndex;
                break;

            case "End":
                _preventKeyDefault = true;
                _highlightedIndex = maxIndex;
                break;

            case "Enter":
            case "Tab":
                _preventKeyDefault = true;
                await SelectHighlighted();
                break;

            case "Escape":
                _preventKeyDefault = true;
                await Close();
                break;
        }
    }

    private async Task SelectHighlighted()
    {
        if (_highlightedIndex == -1 && AllowNull)
        {
            await SelectValue(default);
        }
        else if (_highlightedIndex >= 0 && _highlightedIndex < _filteredItems.Count)
        {
            await SelectItem(_filteredItems[_highlightedIndex]);
        }
        else
        {
            await Close();
        }
    }

    private async Task SelectItem(TItem item)
    {
        if (ValueField is not null)
        {
            await SelectValue(ValueField(item));
        }
        else
        {
            await Close();
        }
    }

    private async Task SelectValue(TValue? value)
    {
        Value = value;
        UpdateSelectedItem();
        await ValueChanged.InvokeAsync(value);
        await Close();
    }
}
