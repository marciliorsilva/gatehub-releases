// Type definitions for WebView2 IPC communication

export interface IPCMessage {
  action: string;
  data?: unknown;
  requestId?: string;
  sessionId?: string;
}

export interface IPCResponse<T = unknown> {
  success: boolean;
  data?: T;
  error?: string;
  errorCode?: string;
  requestId?: string;
}

// WebView2 Chrome API types
declare global {
  interface Window {
    chrome?: {
      webview?: {
        postMessage(message: unknown): void;
        addEventListener(event: 'message', handler: (event: MessageEvent) => void): void;
      };
    };
    /** Called by C# ExecuteScriptAsync to deliver IPC responses */
    handleIPCResponse?: (responseJson: string) => void;
    /** Called by C# ExecuteScriptAsync to push realtime events */
    handleRealtimePush?: (eventJson: string) => void;
    /** Pending IPC request callbacks */
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    pendingRequests?: Map<string, (response: any) => void>;
  }
}

export {};
