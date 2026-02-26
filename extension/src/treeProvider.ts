import * as vscode from "vscode";
import { InspectorClient } from "./client";
import { InspectNode } from "./types";

export class WpfTreeItem extends vscode.TreeItem {
  constructor(public readonly node: InspectNode) {
    super(
      labelFor(node),
      node.children?.length ? vscode.TreeItemCollapsibleState.Collapsed : vscode.TreeItemCollapsibleState.None
    );

    this.contextValue = "wpfNode";
    this.description = node.dataContextType ?? "";
    this.tooltip = new vscode.MarkdownString(buildTooltip(node));
    this.command = {
      command: "wpfInspector.showDetails",
      title: "Show Details",
      arguments: [node]
    };
  }
}

export class WpfTreeProvider implements vscode.TreeDataProvider<WpfTreeItem> {
  private readonly _onDidChangeTreeData = new vscode.EventEmitter<WpfTreeItem | undefined | void>();
  readonly onDidChangeTreeData = this._onDidChangeTreeData.event;

  private roots: InspectNode[] = [];

  constructor(private readonly client: InspectorClient) {}

  async refresh(): Promise<void> {
    this.roots = await this.client.getTree();
    this._onDidChangeTreeData.fire();
  }

  getTreeItem(element: WpfTreeItem): vscode.TreeItem {
    return element;
  }

  getChildren(element?: WpfTreeItem): Thenable<WpfTreeItem[]> {
    if (!element) {
      return Promise.resolve(this.roots.map((n) => new WpfTreeItem(n)));
    }
    return Promise.resolve((element.node.children ?? []).map((n) => new WpfTreeItem(n)));
  }
}

function labelFor(node: InspectNode): string {
  const suffix = node.name ? ` (${node.name})` : "";
  return `${node.typeName}${suffix}`;
}

function buildTooltip(node: InspectNode): string {
  const lines = [
    `**Type:** ${escapeMd(node.typeName)}`,
    node.name ? `**Name:** ${escapeMd(node.name)}` : "",
    node.automationId ? `**AutomationId:** ${escapeMd(node.automationId)}` : "",
    node.dataContextType ? `**DataContext:** ${escapeMd(node.dataContextType)}` : "",
    node.bounds ? `**Bounds:** ${node.bounds.x}, ${node.bounds.y}, ${node.bounds.width}x${node.bounds.height}` : ""
  ].filter(Boolean);
  return lines.join("\n\n");
}

function escapeMd(value: string): string {
  return value.replace(/[\\`*_{}\[\]()#+\-.!]/g, "\\$&");
}
