# Blazor Hybrid (MAUI) Migration Plan

This document outlines how to migrate the GTD app from Blazor Server to Blazor Hybrid using .NET MAUI, enabling offline-first functionality and native platform features.

## Why Migrate?

| Current (Blazor Server) | Target (Blazor Hybrid) |
|------------------------|------------------------|
| Requires constant connection | Works offline |
| Every interaction hits server | Instant local response |
| Server memory per user | Runs entirely on device |
| Web browser only | Native desktop/mobile apps |
| No native integrations | System tray, notifications, global shortcuts |

## What's Preserved

The good news: most of your code transfers directly.

### Fully Reusable (No Changes)

- **Razor Components**: All `.razor` files in `Features/*/UI/`
- **Component CSS**: Scoped styles work identically
- **Services**: `IActionService`, `IInboxService`, etc.
- **EF Core + SQLite**: Already using the right database
- **Fluxor Stores**: State management works the same
- **Domain Logic**: Entities, DTOs, validation

### Minor Modifications Needed

- **Program.cs**: Different host builder pattern
- **wwwroot/**: Slightly different asset handling
- **_Imports.razor**: May need MAUI-specific imports

### New Code Required

- **MAUI Shell**: App navigation structure
- **Platform Projects**: iOS, Android, Windows, macOS entry points
- **Sync Service**: If multi-device sync desired
- **Native Features**: Notifications, shortcuts, tray icon

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│ GTDApp.Maui (New)                                               │
│ ├── Platforms/                                                  │
│ │   ├── Windows/                                                │
│ │   ├── MacCatalyst/                                            │
│ │   ├── iOS/                                                    │
│ │   └── Android/                                                │
│ ├── MauiProgram.cs          ← New entry point                   │
│ └── MainPage.xaml           ← Hosts BlazorWebView               │
├─────────────────────────────────────────────────────────────────┤
│ GTDApp.UI (Shared - mostly your existing code)                  │
│ ├── Features/                                                   │
│ │   ├── Actions/UI/*.razor                                      │
│ │   ├── Inbox/UI/*.razor                                        │
│ │   └── ...                                                     │
│ ├── Components/                                                 │
│ │   ├── Layout/MainLayout.razor                                 │
│ │   └── ...                                                     │
│ └── wwwroot/                                                    │
├─────────────────────────────────────────────────────────────────┤
│ GTDApp.Core (Shared - your existing code)                       │
│ ├── Features/                                                   │
│ │   ├── Actions/ActionItem.cs, ActionService.cs, ...            │
│ │   ├── Inbox/...                                               │
│ │   └── ...                                                     │
│ ├── Shared/                                                     │
│ └── Infrastructure/                                             │
└─────────────────────────────────────────────────────────────────┘
```

### Project Structure Options

**Option A: Split into Libraries (Recommended for real product)**
```
src/
├── GTDApp.Core/           # Entities, Services, EF Core (class library)
├── GTDApp.UI/             # Razor components, Fluxor (Razor class library)
├── GTDApp.Maui/           # MAUI host (executable)
└── GTDApp.Server/         # Optional: Sync API (web project)
```

**Option B: Single MAUI Project (Simpler, fine for personal use)**
```
src/
├── GTDApp.Maui/           # Everything in one project
│   ├── Features/          # Moved from current project
│   ├── Shared/
│   └── ...
```

---

## Migration Steps

### Phase 1: Project Setup

#### 1.1 Create MAUI Project

```bash
# Create new MAUI Blazor Hybrid project
dotnet new maui-blazor -n GTDApp.Maui -o src/GTDApp.Maui

# Or if splitting into libraries first:
dotnet new razorclasslib -n GTDApp.UI -o src/GTDApp.UI
dotnet new classlib -n GTDApp.Core -o src/GTDApp.Core
dotnet new maui-blazor -n GTDApp.Maui -o src/GTDApp.Maui
```

#### 1.2 Update Solution

```bash
dotnet sln add src/GTDApp.Maui/GTDApp.Maui.csproj
# Add references between projects as needed
```

#### 1.3 Configure Target Frameworks

```xml
<!-- GTDApp.Maui.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>net9.0-windows10.0.19041.0;net9.0-maccatalyst</TargetFrameworks>
    <!-- Add iOS/Android if targeting mobile -->
    <!-- <TargetFrameworks>$(TargetFrameworks);net9.0-ios;net9.0-android</TargetFrameworks> -->
    <OutputType>Exe</OutputType>
    <UseMaui>true</UseMaui>
  </PropertyGroup>
</Project>
```

### Phase 2: Move Shared Code

#### 2.1 Copy Feature Folders

Move these to shared library or MAUI project:
- `Features/` (all of it)
- `Shared/`
- `Infrastructure/DependencyInjection.cs`

#### 2.2 Copy Razor Components

Move to shared UI library or MAUI project:
- `Web/Components/` → `Components/`
- `wwwroot/` → `wwwroot/` (in MAUI project)

#### 2.3 Update Namespaces

Find and replace:
- `GTDApp.Web` → `GTDApp.Maui` (or `GTDApp.UI`)

### Phase 3: Configure MAUI Host

#### 3.1 MauiProgram.cs

```csharp
using Microsoft.Extensions.Logging;
using GTDApp.Infrastructure;

namespace GTDApp.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        // Your existing DI registration
        builder.Services.AddInfrastructure(GetDatabasePath());

        // Fluxor
        builder.Services.AddFluxor(options => options
            .ScanAssemblies(typeof(MauiProgram).Assembly)
            .UseReduxDevTools());

        return builder.Build();
    }

    private static string GetDatabasePath()
    {
        // Platform-specific database location
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(folder, "GTDApp", "gtd.db");
    }
}
```

#### 3.2 MainPage.xaml

```xml
<?xml version="1.0" encoding="utf-8" ?>
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:local="clr-namespace:GTDApp.Maui"
             x:Class="GTDApp.Maui.MainPage"
             BackgroundColor="{DynamicResource PageBackgroundColor}">

    <BlazorWebView x:Name="blazorWebView" HostPage="wwwroot/index.html">
        <BlazorWebView.RootComponents>
            <RootComponent Selector="#app" ComponentType="{x:Type local:Components.Routes}" />
        </BlazorWebView.RootComponents>
    </BlazorWebView>

</ContentPage>
```

#### 3.3 wwwroot/index.html

```html
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>GTD App</title>
    <base href="/" />
    <link rel="stylesheet" href="css/app.css" />
</head>
<body>
    <div id="app">Loading...</div>

    <div id="blazor-error-ui">
        An unhandled error has occurred.
        <a href="" class="reload">Reload</a>
    </div>

    <script src="_framework/blazor.webview.js"></script>
</body>
</html>
```

### Phase 4: Handle Platform Differences

#### 4.1 Database Path

```csharp
// Services/DatabasePathProvider.cs
public interface IDatabasePathProvider
{
    string GetDatabasePath();
}

public class MauiDatabasePathProvider : IDatabasePathProvider
{
    public string GetDatabasePath()
    {
        var folder = FileSystem.AppDataDirectory;
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "gtd.db");
    }
}
```

#### 4.2 File Storage (Attachments)

```csharp
// Current: Uses wwwroot/uploads or similar
// MAUI: Use FileSystem.AppDataDirectory

public class MauiFileStorageService : IFileStorageService
{
    private readonly string _storagePath;

    public MauiFileStorageService()
    {
        _storagePath = Path.Combine(FileSystem.AppDataDirectory, "attachments");
        Directory.CreateDirectory(_storagePath);
    }

    public async Task<string> SaveFileAsync(Stream stream, string fileName)
    {
        var path = Path.Combine(_storagePath, fileName);
        using var fileStream = File.Create(path);
        await stream.CopyToAsync(fileStream);
        return path;
    }
}
```

#### 4.3 Navigation (If Using Shell)

```csharp
// Option A: Keep Blazor Router (recommended - less change)
// Your existing Routes.razor works as-is

// Option B: MAUI Shell for native navigation feel
// More complex, requires rethinking navigation
```

### Phase 5: Native Features (Optional Enhancements)

#### 5.1 System Tray (Windows/macOS)

```csharp
// Platforms/Windows/TrayService.cs
// Uses Windows-specific APIs or community toolkit

public partial class TrayService
{
    public partial void Initialize()
    {
        // Windows-specific tray icon setup
    }
}
```

#### 5.2 Global Keyboard Shortcuts

```csharp
// Quick capture from anywhere
// Platform-specific: RegisterHotKey on Windows, etc.
```

#### 5.3 Native Notifications

```csharp
// Using Plugin.LocalNotification or MAUI Community Toolkit
public class NotificationService
{
    public async Task ShowDueReminder(ActionItem item)
    {
        var notification = new NotificationRequest
        {
            Title = "Task Due",
            Description = item.Title,
            Schedule = new NotificationRequestSchedule
            {
                NotifyTime = item.DueDate
            }
        };

        await LocalNotificationCenter.Current.Show(notification);
    }
}
```

#### 5.4 Widgets (Advanced)

- iOS: WidgetKit
- Android: App Widgets
- Windows: Live Tiles (deprecated) or Widgets board
- Requires platform-specific code

---

## Sync Architecture (If Multi-Device)

For syncing between devices, you'd add a backend API:

```
┌─────────────────┐     ┌─────────────────┐     ┌─────────────────┐
│ Device A        │     │ Sync API        │     │ Device B        │
│ (MAUI App)      │────▶│ (ASP.NET Core)  │◀────│ (MAUI App)      │
│                 │     │                 │     │                 │
│ Local SQLite    │     │ PostgreSQL/     │     │ Local SQLite    │
│                 │     │ Cloud DB        │     │                 │
└─────────────────┘     └─────────────────┘     └─────────────────┘
```

### Sync Approaches

**Option A: Simple Last-Write-Wins**
- Each entity has `ModifiedAt` timestamp
- Sync pushes local changes, pulls remote changes
- Newer timestamp wins conflicts
- Simple but can lose data

**Option B: Operational Transform / CRDT**
- Track individual operations, not just state
- Merge concurrent edits intelligently
- Complex but preserves all changes

**Option C: Use Existing Solution**
- Azure Mobile Apps Offline Sync
- Realm Sync
- Couchbase Lite
- Trade-off: vendor lock-in vs. build effort

### Minimal Sync API

```csharp
// Sync API endpoints
POST /api/sync/push    // Upload local changes
GET  /api/sync/pull    // Download remote changes since timestamp
POST /api/sync/resolve // Handle conflicts

// Sync request model
public class SyncRequest
{
    public DateTime LastSyncedAt { get; set; }
    public List<EntityChange> Changes { get; set; }
}

public class EntityChange
{
    public string EntityType { get; set; }
    public int EntityId { get; set; }
    public ChangeType Type { get; set; }  // Create, Update, Delete
    public JsonDocument Data { get; set; }
    public DateTime ModifiedAt { get; set; }
}
```

---

## Testing Strategy

### Unit Tests (Unchanged)

Your existing service tests work identically—they test business logic, not hosting.

### Integration Tests

```csharp
// Test MAUI-specific services
public class MauiDatabasePathProviderTests
{
    [Fact]
    public void GetDatabasePath_ReturnsValidPath()
    {
        var provider = new MauiDatabasePathProvider();
        var path = provider.GetDatabasePath();

        Assert.True(Directory.Exists(Path.GetDirectoryName(path)));
    }
}
```

### UI Tests

- **Playwright/Selenium**: Don't work (no browser)
- **Appium**: Works for MAUI apps
- **MAUI Testing**: `Microsoft.Maui.TestUtils` (emerging)

---

## Deployment

### Windows

```bash
# Build MSIX package
dotnet publish -f net9.0-windows10.0.19041.0 -c Release

# Options:
# - Microsoft Store (review process)
# - Side-loading (enterprise)
# - Direct download (self-signed or purchased cert)
```

### macOS

```bash
# Build .app bundle
dotnet publish -f net9.0-maccatalyst -c Release

# Options:
# - Mac App Store (review process, sandboxing)
# - Direct download with notarization
```

### Mobile (If Targeting)

- iOS: App Store (requires Apple Developer account, $99/year)
- Android: Google Play or direct APK

---

## Estimated Effort

| Phase | Effort | Notes |
|-------|--------|-------|
| Project setup | 2-4 hours | Boilerplate, references |
| Move shared code | 2-4 hours | Copy, namespace updates |
| Configure MAUI host | 4-8 hours | MauiProgram, platform quirks |
| Platform differences | 4-8 hours | Paths, file storage |
| Basic native features | 8-16 hours | Tray, notifications |
| Sync (if needed) | 20-40+ hours | Backend API, conflict resolution |
| Testing & polish | 8-16 hours | Platform-specific bugs |

**Total for basic migration**: ~20-40 hours
**With sync and native features**: ~60-100+ hours

---

## Resources

### Official Docs
- [.NET MAUI Blazor Hybrid](https://learn.microsoft.com/en-us/aspnet/core/blazor/hybrid/)
- [MAUI Documentation](https://learn.microsoft.com/en-us/dotnet/maui/)

### Community
- [MAUI Community Toolkit](https://github.com/CommunityToolkit/Maui)
- [Blazor Hybrid Samples](https://github.com/dotnet/maui-samples)

### Packages You'll Likely Need
- `CommunityToolkit.Maui` - Common MAUI helpers
- `Plugin.LocalNotification` - Cross-platform notifications
- `SQLitePCLRaw.bundle_e_sqlite3` - SQLite for all platforms

---

## Decision Checklist

Before migrating, confirm:

- [ ] Primary target is desktop (Windows/macOS)? MAUI is solid there.
- [ ] Mobile required? MAUI mobile has more quirks—test early.
- [ ] Offline-first is a requirement? This is the main driver.
- [ ] Multi-device sync needed? Budget significant time for this.
- [ ] Native features (tray, shortcuts) important? MAUI enables these.
- [ ] App store distribution acceptable? Or prefer web distribution?

If most answers are "no", Blazor Server or WASM might still be the right call.
