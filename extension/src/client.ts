import { request } from "http";
import * as vscode from "vscode";
import { InspectNode } from "./types";

export class InspectorClient {
  private get endpoint(): URL {
    const raw = vscode.workspace.getConfiguration().get<string>("wpfInspector.endpoint") || "http://127.0.0.1:47831";
    return new URL(raw.endsWith("/") ? raw : `${raw}/`);
  }

  async ping(): Promise<void> {
    await this.getJson<{ ok: boolean }>("health");
  }

  async getTree(): Promise<InspectNode[]> {
    return this.getJson<InspectNode[]>("tree");
  }

  async getNode(nodeId: string): Promise<InspectNode> {
    return this.getJson<InspectNode>(`node/${encodeURIComponent(nodeId)}`);
  }

  async highlight(nodeId: string): Promise<void> {
    await this.post(`highlight/${encodeURIComponent(nodeId)}`);
  }

  private async getJson<T>(path: string): Promise<T> {
    return this.rawRequest<T>(path, "GET");
  }

  private async post(path: string): Promise<void> {
    await this.rawRequest(path, "POST");
  }

  private rawRequest<T = void>(path: string, method: "GET" | "POST" = "GET"): Promise<T> {
    const endpoint = this.endpoint;
    const url = new URL(path, endpoint);

    return new Promise((resolve, reject) => {
      const req = request(
        {
          protocol: url.protocol,
          host: url.hostname,
          port: url.port,
          path: `${url.pathname}${url.search}`,
          method,
          timeout: 5000
        },
        (res) => {
          let body = "";
          res.setEncoding("utf8");
          res.on("data", (chunk) => {
            body += chunk;
          });
          res.on("end", () => {
            const status = res.statusCode ?? 500;
            if (status < 200 || status >= 300) {
              reject(new Error(`HTTP ${status}: ${body || "request failed"}`));
              return;
            }

            if (!body.trim()) {
              resolve(undefined as T);
              return;
            }

            try {
              resolve(JSON.parse(body) as T);
            } catch (error) {
              reject(error);
            }
          });
        }
      );

      req.on("timeout", () => {
        req.destroy(new Error("Request timed out"));
      });
      req.on("error", reject);
      req.end();
    });
  }
}
