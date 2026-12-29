export type Theme = 'light' | 'dark'
export type Kind = '手动' | '定时' | '快捷'
export interface Game {
  id: number
  name: string
  save: string
  path: string
  exe: string
  steamId: string
  patterns: string[] | null
  cover: string
  hero: string
  interval: number
  auto: boolean
  favorite: boolean
  current: number | null
  count: number
  running: boolean
}
export interface Backup {
  id: number
  gameId: number
  time: string
  kind: Kind
  note: string
  path: string
  bytes: number
  image: string
}
export interface Settings {
  theme: Theme
  key: string
  notify: boolean
  capture: boolean
}
export interface Library {
  games: Game[]
  selectedId: number | null
  records: Backup[]
  settings: Settings
  remaining: number
  maximized: boolean
  hotkeyError: string
}
export interface SteamEntry { id: string; name: string }
export interface SaveChoice { folder: string; patterns: string[] | null }
export interface SteamDetails { name: string; exe: string; locations: SaveChoice[]; cover: string; hero: string }
export type ExeDetails = Pick<Game, 'exe'|'name'|'steamId'|'cover'|'hero'>
export interface Job {
  gameId: number
  name: string
  kind: Kind | '恢复'
  progress: number
}
export type HostEvent =
  | { type: 'state'; state: Library }
  | { type: 'tick'; gameId: number; remaining: number }
  | { type: 'running'; ids: number[] }
  | { type: 'window'; maximized: boolean }
  | { type: 'progress'; job: Job }
  | { type: 'complete'; job: Job; recordId: number }
  | { type: 'failure'; job: Job; error: string }
  | { type: 'alert'; error: string }

type Commands = {
  init: [undefined, Library]
  select: [{ gameId: number }, void]
  saveGame: [Omit<Game,'count'|'running'>, void]
  favorite: [{ gameId: number; favorite: boolean }, void]
  removeGame: [{ gameId: number }, void]
  schedule: [{ gameId: number; auto: boolean; interval: number }, void]
  settings: [Settings, void]
  backup: [{ gameId: number; note: string }, void]
  restore: [{ gameId: number; backupId: number }, void]
  retry: [undefined, void]
  deleteBackup: [{ gameId: number; backupId: number }, void]
  editNote: [{ gameId: number; backupId: number; note: string }, void]
  browse: [{ kind: 'save'|'path'|'exe'|'cover' }, string]
  openFolder: [{ gameId: number; backupId?: number; kind: 'save'|'path'|'backup' }, void]
  steam: [undefined, SteamEntry[]]
  resolveSteam: [{ steamId: string }, SteamDetails]
  resolveExe: [{ exe: string }, ExeDetails]
  window: [{ action: 'min'|'max'|'close'|'drag' }, void]
}
type Response = { type: 'response'; id: number; result: unknown; error?: string }
interface WebView {
  postMessage(message: unknown): void
  addEventListener(name: 'message', fn: (event: MessageEvent<HostEvent | Response>) => void): void
}
const view = (window as Window & { chrome?: { webview?: WebView } }).chrome?.webview
let sequence = 0
const pending = new Map<number, (reply: Response) => void>()
const listeners = new Set<(event: HostEvent) => void>()
view?.addEventListener('message', ({data}) => {
  if (data.type === 'response') {
    pending.get(data.id)?.(data)
    pending.delete(data.id)
  } else {
    listeners.forEach(handle => handle(data))
  }
})

export function listen(handle: (event: HostEvent) => void) {
  listeners.add(handle)
  return () => { listeners.delete(handle) }
}
export function invoke<K extends keyof Commands>(method: K, ...args: Commands[K][0] extends undefined ? [] : [Commands[K][0]]): Promise<Commands[K][1]> {
  return new Promise((resolve, reject) => {
    if (!view) return reject(new Error('请在 AutoArchive Next 桌面应用中打开。'))
    const id = ++sequence
    pending.set(id, reply => reply.error ? reject(new Error(reply.error)) : resolve(reply.result as Commands[K][1]))
    view.postMessage({ id, method, data: args[0] ?? null })
  })
}
export const imageUrl = (file: string) => file ? 'https://images.autoarchive.local/' + encodeURIComponent(file) : ''
