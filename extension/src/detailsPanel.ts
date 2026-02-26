import * as vscode from "vscode";
import { InspectNode } from "./types";

export class DetailsPanel {
  private panel: vscode.WebviewPanel | undefined;

  show(node: InspectNode): void {
    if (!this.panel) {
      this.panel = vscode.window.createWebviewPanel(
        "wpfInspectorDetails",
        "WPF Inspector Details",
        vscode.ViewColumn.Beside,
        { enableScripts: false, retainContextWhenHidden: true }
      );

      this.panel.onDidDispose(() => {
        this.panel = undefined;
      });
    }

    this.panel.title = `WPF Details: ${node.typeName}`;
    this.panel.webview.html = renderHtml(node);
    this.panel.reveal(vscode.ViewColumn.Beside, true);
  }
}

function renderHtml(node: InspectNode): string {
  const props = Object.entries(node.properties ?? {})
    .sort(([a], [b]) => a.localeCompare(b))
    .map(([key, value]) => `<tr><td>${escapeHtml(key)}</td><td>${escapeHtml(value)}</td></tr>`)
    .join("\n");

  const bounds = node.bounds
    ? `${node.bounds.x}, ${node.bounds.y}, ${node.bounds.width} × ${node.bounds.height}`
    : "n/a";

  return `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <style>
    body { font-family: Arial, sans-serif; padding: 16px; }
    h1 { font-size: 18px; margin-bottom: 12px; }
    .meta { margin: 6px 0; }
    table { width: 100%; border-collapse: collapse; margin-top: 16px; }
    th, td { border: 1px solid #ccc; padding: 6px 8px; text-align: left; vertical-align: top; }
    th { background: #f3f3f3; }
    code { font-family: Consolas, monospace; }
  </style>
</head>
<body>
  <h1>${escapeHtml(node.typeName)}</h1>
  <div class="meta"><strong>Name:</strong> <code>${escapeHtml(node.name ?? "")}</code></div>
  <div class="meta"><strong>AutomationId:</strong> <code>${escapeHtml(node.automationId ?? "")}</code></div>
  <div class="meta"><strong>DataContext:</strong> <code>${escapeHtml(node.dataContextType ?? "")}</code></div>
  <div class="meta"><strong>Bounds:</strong> <code>${escapeHtml(bounds)}</code></div>
  <div class="meta"><strong>Children:</strong> <code>${node.children?.length ?? 0}</code></div>
  <table>
    <thead>
      <tr><th>Property</th><th>Value</th></tr>
    </thead>
    <tbody>
      ${props || '<tr><td colspan="2">No properties available.</td></tr>'}
    </tbody>
  </table>
</body>
</html>`;
}

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/\"/g, "&quot;")
    .replace(/'/g, "&#39;");
}
