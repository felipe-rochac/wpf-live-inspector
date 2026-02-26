import * as vscode from "vscode";
import { InspectorClient } from "./client";
import { DetailsPanel } from "./detailsPanel";
import { WpfTreeProvider, WpfTreeItem } from "./treeProvider";
import { InspectNode } from "./types";

let autoRefreshTimer: NodeJS.Timeout | undefined;

export async function activate(context: vscode.ExtensionContext): Promise<void> {
  const client = new InspectorClient();
  const treeProvider = new WpfTreeProvider(client);
  const detailsPanel = new DetailsPanel();

  context.subscriptions.push(vscode.window.registerTreeDataProvider("wpfInspector.tree", treeProvider));

  context.subscriptions.push(
    vscode.commands.registerCommand("wpfInspector.connect", async () => {
      await withProgress("Connecting to WPF inspector", async () => {
        await client.ping();
        await treeProvider.refresh();
      });
      configureAutoRefresh(treeProvider);
      vscode.window.showInformationMessage("Connected to WPF inspector.");
    })
  );

  context.subscriptions.push(
    vscode.commands.registerCommand("wpfInspector.refresh", async () => {
      await safeRefresh(treeProvider);
    })
  );

  context.subscriptions.push(
    vscode.commands.registerCommand("wpfInspector.showDetails", async (node: InspectNode | WpfTreeItem) => {
      const selected = unwrapNode(node);
      const full = await client.getNode(selected.id);
      detailsPanel.show(full);
    })
  );

  context.subscriptions.push(
    vscode.commands.registerCommand("wpfInspector.highlightNode", async (node: InspectNode | WpfTreeItem) => {
      const selected = unwrapNode(node);
      await client.highlight(selected.id);
      vscode.window.setStatusBarMessage(`Highlighted ${selected.typeName}`, 2500);
    })
  );

  context.subscriptions.push(
    vscode.commands.registerCommand("wpfInspector.setEndpoint", async () => {
      const config = vscode.workspace.getConfiguration();
      const current = config.get<string>("wpfInspector.endpoint") || "http://127.0.0.1:47831";
      const next = await vscode.window.showInputBox({
        prompt: "Enter WPF inspector endpoint",
        value: current,
        placeHolder: "http://127.0.0.1:47831"
      });

      if (!next) {
        return;
      }

      await config.update("wpfInspector.endpoint", next, vscode.ConfigurationTarget.Global);
      vscode.window.showInformationMessage(`WPF inspector endpoint updated to ${next}`);
    })
  );

  vscode.workspace.onDidChangeConfiguration((e) => {
    if (e.affectsConfiguration("wpfInspector.autoRefreshMs")) {
      configureAutoRefresh(treeProvider);
    }
  });

  configureAutoRefresh(treeProvider);
}

export function deactivate(): void {
  if (autoRefreshTimer) {
    clearInterval(autoRefreshTimer);
    autoRefreshTimer = undefined;
  }
}

function configureAutoRefresh(treeProvider: WpfTreeProvider): void {
  if (autoRefreshTimer) {
    clearInterval(autoRefreshTimer);
    autoRefreshTimer = undefined;
  }

  const ms = vscode.workspace.getConfiguration().get<number>("wpfInspector.autoRefreshMs") || 0;
  if (ms <= 0) {
    return;
  }

  autoRefreshTimer = setInterval(() => {
    safeRefresh(treeProvider).catch(() => undefined);
  }, ms);
}

async function safeRefresh(treeProvider: WpfTreeProvider): Promise<void> {
  try {
    await treeProvider.refresh();
  } catch (error) {
    const message = error instanceof Error ? error.message : String(error);
    vscode.window.setStatusBarMessage(`WPF inspector refresh failed: ${message}`, 3000);
  }
}

async function withProgress<T>(title: string, work: () => Promise<T>): Promise<T> {
  return vscode.window.withProgress(
    {
      location: vscode.ProgressLocation.Notification,
      title,
      cancellable: false
    },
    async () => work()
  );
}

function unwrapNode(node: InspectNode | WpfTreeItem): InspectNode {
  return node instanceof WpfTreeItem ? node.node : node;
}
