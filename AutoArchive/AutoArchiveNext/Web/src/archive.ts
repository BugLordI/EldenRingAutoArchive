import { computed, nextTick, reactive, ref, shallowRef } from 'vue'
import { invoke, listen, type Backup, type HostEvent, type Job, type Library } from './bridge'

export type DialogMode = 'add' | 'folders' | 'settings' | 'history' | 'interval' | 'detail' | 'remove' |
  'delete' | 'note' | 'restore' | 'failure'

type Notice = { text: string; game?: string; action?: 'retry' | 'settings' | 'detail'; title?: string }

export const library = shallowRef<Library>()
export const initializingError = ref('')
export const game = computed(() => library.value?.games.find(item => item.id === library.value!.selectedId))
export const records = computed(() => library.value?.records ?? [])
export const settings = computed(() => library.value!.settings)
export const remaining = ref(0)
export const maximized = ref(false)
export const job = shallowRef<Job>()
export const notice = shallowRef<Notice>()
export const dialog = ref<DialogMode>()
export const dialogRecord = shallowRef<Backup>()
export const dialogError = ref('')
export const inLibrary = ref(false)
export const query = ref('')
export const shelf = reactive({ query: '', favorites: false, compact: false, scroll: 0 })
const frames = reactive(new Map<number, number>())
const drafts = reactive(new Map<number, string>())
export const selectedId = computed(() => game.value ? frames.get(game.value.id) : undefined)
export const draft = computed({
  get: () => game.value ? drafts.get(game.value.id) ?? '' : '',
  set: (note: string) => { drafts.set(game.value!.id, note) }
})

let timeout: ReturnType<typeof setTimeout>
export function tell(message?: Notice) {
  clearTimeout(timeout)
  notice.value = message
  if (message && !message.action) timeout = setTimeout(() => { notice.value = undefined }, 3200)
}

export function report(error: unknown) {
  const text = error instanceof Error ? error.message : String(error)
  if (dialog.value) dialogError.value = text
  else tell({ text, action: 'detail', title: '操作失败' })
}

export async function execute(request: Promise<void>) {
  try {
    await request
    return true
  } catch (error) {
    report(error)
    return false
  }
}

export function open(mode: DialogMode, record?: Backup) {
  dialogError.value = ''
  dialogRecord.value = record
  dialog.value = mode
}

export function dismiss() {
  dialog.value = undefined
  dialogError.value = ''
}

export function setFrame(record: Backup) {
  frames.set(record.gameId, record.id)
}

export function replay(record?: Backup) {
  if (record) {
    query.value = ''
    setFrame(record)
  }
  inLibrary.value = false
  nextTick(() => document.querySelector<HTMLElement>('.frame[aria-current=true],.stage.no-records .venue button')?.focus({preventScroll:true}))
}

export async function saveBackup(note = draft.value) {
  await execute(invoke('backup', { gameId: game.value!.id, note: note.trim() }))
}

export async function switchTheme() {
  const theme = settings.value.theme === 'dark' ? 'light' : 'dark'
  await execute(invoke('settings', { ...settings.value, theme }))
}

function setMax(value: boolean) {
  maximized.value = value
  document.documentElement.dataset.max = String(value)
}

function setState(data: Library) {
  if (data.selectedId !== library.value?.selectedId) query.value = ''
  if (data.hotkeyError && data.hotkeyError !== library.value?.hotkeyError) {
    tell({ text: data.hotkeyError, title: '快捷键不可用', action: 'settings' })
  } else if (!data.hotkeyError && notice.value?.action === 'settings') tell()
  if (!data.games.length) inLibrary.value = false
  library.value = data
  remaining.value = data.remaining
  setMax(data.maximized)
  document.documentElement.dataset.theme = data.settings.theme
}

function receive(event: HostEvent) {
  switch (event.type) {
    case 'state': setState(event.state); break
    case 'tick':
      if (event.gameId === game.value?.id) remaining.value = event.remaining
      break
    case 'window': setMax(event.maximized); break
    case 'running':
      if (library.value) {
        const active = new Set(event.ids)
        library.value = { ...library.value, games: library.value.games.map(g => ({ ...g, running: active.has(g.id) })) }
      }
      break
    case 'progress':
      if (!job.value) tell()
      job.value = event.job
      break
    case 'complete': {
      const { kind, name, gameId } = event.job
      job.value = undefined
      if (kind === '手动') drafts.delete(gameId)
      if (kind === '手动' || kind === '快捷') {
        frames.set(gameId, event.recordId)
        if (game.value?.id === gameId) query.value = ''
      }
      if (settings.value.notify || kind === '恢复') {
        tell({ text: kind === '恢复' ? '存档已恢复' : kind + '备份完成', game: name })
      }
      break
    }
    case 'failure':
      job.value = undefined
      tell({ text: event.error, title: event.job.kind === '恢复' ? '恢复失败' : '备份失败', action: 'retry' })
      break
    case 'alert': report(event.error); break
  }
}

export function subscribe() {
  return listen(receive)
}

export async function initialize() {
  initializingError.value = ''
  try {
    setState(await invoke('init'))
  } catch (error) {
    initializingError.value = error instanceof Error ? error.message : String(error)
  }
}
