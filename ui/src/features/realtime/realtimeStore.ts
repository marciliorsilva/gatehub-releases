import type { RealtimeStatusInfo, ComandaStatusChangedPayload, RealtimePushEvent } from './types';

type StatusListener = (status: RealtimeStatusInfo) => void;
type ComandaEventListener = (payload: ComandaStatusChangedPayload) => void;

class RealtimeStore {
  private _status: RealtimeStatusInfo | null = null;
  private _statusListeners = new Set<StatusListener>();
  private _comandaListeners = new Set<ComandaEventListener>();

  getStatus(): RealtimeStatusInfo | null {
    return this._status;
  }

  setStatus(status: RealtimeStatusInfo) {
    this._status = status;
    this._statusListeners.forEach(fn => fn(status));
  }

  /** Subscribe to status changes. Returns an unsubscribe function. */
  onStatus(fn: StatusListener): () => void {
    this._statusListeners.add(fn);
    return () => this._statusListeners.delete(fn);
  }

  /** Subscribe to comanda events from remote machines. Returns an unsubscribe function. */
  onComandaEvent(fn: ComandaEventListener): () => void {
    this._comandaListeners.add(fn);
    return () => this._comandaListeners.delete(fn);
  }

  handlePush(eventJson: string): void {
    try {
      const event = JSON.parse(eventJson) as RealtimePushEvent;
      if (event.type === 'realtimeStatusChanged') {
        this.setStatus(event.data);
      } else if (event.type === 'realtimeComandaStatusChanged') {
        this._comandaListeners.forEach(fn => fn(event.data));
      }
    } catch {
      // malformed push — ignore
    }
  }
}

export const realtimeStore = new RealtimeStore();

// Register the global handler so the C# backend can call it via ExecuteScriptAsync.
// This runs at module-import time — before any component mounts.
if (typeof window !== 'undefined') {
  window.handleRealtimePush = (json: string) => realtimeStore.handlePush(json);
}
