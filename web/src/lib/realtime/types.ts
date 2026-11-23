/** Tên hub (đường dẫn `/hubs/<tên>` ở backend, xem `docs/realtime-contract.md`). */
export type HubName = 'chat' | 'notifications' | 'classroom' | 'quiz-battle'

/**
 * Trạng thái kết nối hiển thị cho người dùng:
 * - `idle`: chưa ai dùng hub; `connecting`: đang bắt tay lần đầu; `connected`;
 * - `reconnecting`: rớt kết nối, đang thử lại; `disconnected`: đã thử hết lượt;
 * - `limited`: server huỷ kết nối ngay sau bắt tay (vượt trần 5 kết nối/người/hub).
 */
export type HubStatus =
  'idle' | 'connecting' | 'connected' | 'reconnecting' | 'disconnected' | 'limited'

/**
 * Phần của `HubConnection` (`@microsoft/signalr`) mà app dùng — để test thay bằng `FakeHub`.
 */
export interface HubConnectionLike {
  readonly state: string
  start(): Promise<void>
  stop(): Promise<void>
  on(event: string, handler: (...args: never[]) => void): void
  off(event: string, handler: (...args: never[]) => void): void
  invoke<T = unknown>(method: string, ...args: unknown[]): Promise<T>
  onreconnecting(callback: (error?: Error) => void): void
  onreconnected(callback: (connectionId?: string) => void): void
  onclose(callback: (error?: Error) => void): void
}

export type HubFactory = (
  name: HubName,
  options: { accessTokenFactory: () => Promise<string> },
) => HubConnectionLike
