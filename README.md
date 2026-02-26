# WPF Live Inspector for VS Code

This repository contains a complete starter implementation for a VS Code extension that displays live WPF objects from a running WPF application.

## What is included

- `extension/`: VS Code extension written in TypeScript
- `wpf-agent/LiveWpfInspector/`: reusable WPF runtime agent library in C#
- `sample-app/SampleWpfApp/`: sample WPF app wired to the agent

## How it works

1. Your WPF app starts an in-process HTTP inspector service.
2. The VS Code extension connects to that service.
3. The extension displays a live tree of WPF objects.
4. You can click a node to inspect details and run highlight overlay on the live UI element.

## Current feature set

- Live visual/logical tree snapshot from all open windows
- Auto-refresh in VS Code
- Details panel for the selected node
- Highlight selected element inside the running WPF app
- Endpoint configuration from the extension settings

## Build prerequisites

### On Windows for the WPF side

- .NET 8 SDK
- Windows desktop workload / WPF support

### For the VS Code extension

- Node.js 20+
- npm
- VS Code

## Build and run

### 1. Build the extension

```bash
cd extension
npm install
npm run compile
```

Then open the `extension` folder in VS Code and press `F5` to launch an Extension Development Host.

### 2. Build and run the sample WPF app

```bash
cd sample-app/SampleWpfApp
dotnet run -c Debug
```

The sample app starts the inspector on `http://127.0.0.1:47831/` in `DEBUG` mode.

### 3. Connect from VS Code

In the Extension Development Host:

- Open the **WPF Inspector** activity bar icon
- Run **WPF Inspector: Connect**
- Expand the live visual tree
- Click any node to see details
- Right-click a node and choose **Highlight Node**

## Integrating into your own WPF application

Reference the `LiveWpfInspector` project or package and start the inspector during application startup.

```csharp
using LiveWpfInspector;
using System.Windows;

public partial class App : Application
{
    private InspectorServer? _server;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
#if DEBUG
        _server = ServiceCollectionExtensions.StartLiveInspector();
#endif
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _server?.Dispose();
        base.OnExit(e);
    }
}
```

If you need a different endpoint:

```csharp
_server = ServiceCollectionExtensions.StartLiveInspector("http://127.0.0.1:47832/");
```

Then update the VS Code setting `wpfInspector.endpoint` accordingly.

## Important limitations

- This implementation is intended for **your own WPF app** or another app you can instrument.
- It is **not** a universal attach-to-any-WPF-process debugger replacement.
- Full binding introspection, live property editing, and source mapping are not included yet.
- The tree is derived primarily from the visual tree, with logical fallback where visual children are not available.

## Suggested next improvements

- Add filters and search in the extension
- Show binding expressions and binding errors
- Add source-location navigation when `x:Class`/generated backing data is available
- Add better diff-aware incremental refresh instead of full refresh
- Add a DAP bridge so the extension can auto-connect during C# debug sessions

## Notes about validation

The project structure and code are complete, but this environment cannot execute Windows WPF builds or launch VS Code UI. You should build the WPF side on Windows and run the extension from VS Code as described above.
