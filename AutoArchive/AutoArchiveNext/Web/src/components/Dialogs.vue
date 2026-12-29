<script setup lang="ts">
import { computed, nextTick, reactive, ref, useTemplateRef, watch } from 'vue'
import { invoke } from '../bridge'
import {
  dialog, dialogError, dialogRecord as record, dismiss, draft, execute, game, job,
  library, notice, open, saveBackup, settings, tell, type DialogMode
} from '../archive'
import { day, duration, label, size, stamp } from '../format'
import GameEditor from './GameEditor.vue'
import GameImage from './GameImage.vue'
import HistoryView from './HistoryView.vue'
import Icon from './Icon.vue'
import PathText from './PathText.vue'
import ThemeButton from './ThemeButton.vue'
import ToolButton from './ToolButton.vue'

const box = useTemplateRef('box')
const note = ref('')
const seconds = ref(0)
const options = reactive({ ...settings.value })
const failure = ref('')
const names: Record<DialogMode,string> = {
  add:'添加游戏', folders:'游戏与存档目录', settings:'软件设置', interval:'定时备份间隔',
  history:'备份历史', detail:'备份详情', note:'编辑备注', restore:'恢复这份存档？',
  remove:'移除游戏？', delete:'删除这份备份？', failure:'操作未完成'
}
const title = computed(() => dialog.value === 'note' && !record.value ? '备份并添加备注' : names[dialog.value!])
const submitLabel = computed(() => {
  if (dialog.value === 'note' && !record.value) return '立即备份'
  if (dialog.value === 'delete') return '确认删除'
  if (dialog.value === 'remove') return '移除'
  if (dialog.value === 'restore') return game.value?.running ? '仍要恢复' : '确认恢复'
  return '保存'
})
const destructive = computed(() => ['delete','restore','remove'].includes(dialog.value!))

watch(dialog, async mode => {
  if (!mode) {
    box.value?.close()
    if (document.activeElement === document.body) {
      document.querySelector<HTMLElement>('.frame[aria-current=true],[data-current],.blank button,.dock .save-now')?.focus({ preventScroll:true })
    }
    return
  }
  if (mode === 'interval') seconds.value = game.value!.interval
  if (mode === 'note') note.value = record.value ? record.value.note : draft.value
  if (mode === 'settings') Object.assign(options, settings.value)
  if (mode === 'failure') failure.value = notice.value!.text
  await nextTick()
  const element = box.value!
  if (!element.open) element.showModal()
  element.querySelector('section')!.scrollTop = 0
  const target = destructive.value ? 'footer [data-a=dismiss-modal]' : 'input,textarea,select'
  ;(element.querySelector<HTMLElement>(target) || element.querySelector<HTMLElement>('[data-a=dismiss-modal]'))?.focus({preventScroll:true})
})

function backdrop(event: MouseEvent) {
  const rect = box.value!.getBoundingClientRect()
  if (event.clientX < rect.left || event.clientX > rect.right || event.clientY < rect.top || event.clientY > rect.bottom) dismiss()
}

async function apply() {
  dialogError.value = ''
  const mode = dialog.value
  if (mode === 'settings') {
    if (!await execute(invoke('settings',{...options, theme:settings.value.theme}))) return
    if (library.value?.hotkeyError) {
      dialogError.value = library.value.hotkeyError
      document.getElementById('fast')?.focus()
      return
    }
    dismiss()
    tell({text:'设置已保存'})
    return
  }
  const { id: gameId, auto } = game.value!
  if (mode === 'interval') {
    if (!await execute(invoke('schedule', { gameId, auto, interval:seconds.value }))) return
    tell({text:'已设为每 ' + duration(seconds.value) + ' 备份一次'})
  } else if (mode === 'note' && !record.value) {
    draft.value = note.value
    dismiss()
    await saveBackup()
    return
  } else if (mode === 'remove') {
    if (!await execute(invoke('removeGame', { gameId }))) return
    tell({text:'已从游戏库移除'})
  } else {
    const backupId = record.value!.id
    if (mode === 'restore') {
      dismiss()
      await execute(invoke('restore',{ gameId, backupId }))
      return
    }
    if (mode === 'note') {
      if (!await execute(invoke('editNote',{gameId, backupId, note:note.value.trim()}))) return
      tell({text:'备注已保存'})
    } else if (mode === 'delete') {
      if (!await execute(invoke('deleteBackup',{gameId, backupId}))) return
      tell({text:'备份已删除'})
    }
  }
  dismiss()
}
</script>

<template>
  <dialog ref="box" :data-mode="dialog" aria-labelledby="dialog-heading" @cancel.prevent="dismiss" @click.self="backdrop">
    <template v-if="dialog">
      <header>
        <h2 id="dialog-heading">{{ title }}</h2>
        <div class="row">
          <ThemeButton v-if="dialog === 'settings'" />
          <ToolButton icon="x" title="关闭" data-a="dismiss-modal" @click="dismiss" />
        </div>
      </header>
      <p v-if="dialogError" role="alert" class="form-error wrap">{{ dialogError }}</p>
      <GameEditor v-if="dialog === 'add' || dialog === 'folders'" :adding="dialog === 'add'" />
      <HistoryView v-else-if="dialog === 'history'" />
      <template v-else-if="dialog === 'failure'">
        <section><p class="wrap">{{ failure }}</p></section>
        <footer><ToolButton class="primary" @click="dismiss">知道了</ToolButton></footer>
      </template>
      <template v-else-if="dialog === 'detail' && record">
        <section>
          <GameImage :file="record.image" class="hero-img" />
          <h3 class="wrap">{{ label(record) }}</h3>
          <p class="text">{{ game?.name }} · {{ record.kind }}备份 · {{ size(record.bytes) }}<br>{{ day(record) }}　{{ stamp(record) }}</p>
          <div class="spread">
            <p class="text">备份位置</p>
            <ToolButton icon="folder" data-a="open-backup" @click="execute(invoke('openFolder', {kind:'backup', gameId:record.gameId, backupId:record.id}))">打开路径</ToolButton>
          </div>
          <div class="path"><PathText :path="record.path" /></div>
        </section>
        <footer>
          <ToolButton icon="trash" title="删除备份" data-a="delete" :disabled="!!job" @click="open('delete',record)" />
          <ToolButton icon="note" data-a="edit" @click="open('note',record)">编辑备注</ToolButton>
          <div class="fill"></div>
          <ToolButton icon="undo" class="primary" data-a="restore" :disabled="!!job" @click="open('restore',record)">恢复存档</ToolButton>
        </footer>
      </template>
      <template v-else>
        <section>
          <form id="dialog-form" @submit.prevent="apply">
            <template v-if="dialog === 'settings'">
              <label class="pair" for="fast">
                快捷备份
                <select id="fast" v-model="options.key" class="value">
                  <option v-for="key in ['F9','F12','F8','Ctrl+Shift+1','Ctrl+Shift+2']" :key="key">{{ key }}</option>
                </select>
              </label>
              <p v-if="library?.hotkeyError && !dialogError" class="alert" role="alert">{{ library.hotkeyError }}</p>
              <label class="pair" for="notify">备份完成提醒<input id="notify" v-model="options.notify" type="checkbox"></label>
              <label class="pair" for="capture">备份时截取游戏窗口<input id="capture" v-model="options.capture" type="checkbox"></label>
              <p class="text">游戏运行且支持截取时，将游戏画面保存在备份回放中。</p>
              <template v-if="game">
                <div class="pair">
                  <span class="cut" :title="game.name">{{ game.name }}</span>
                  <ToolButton icon="folder" data-a="folders" @click="open('folders')">存档目录</ToolButton>
                </div>
                <div class="pair">
                  定时备份间隔
                  <ToolButton class="time-btn" data-a="interval" @click="open('interval')">
                    {{ duration(game.interval) }}<Icon name="down" :size="14" />
                  </ToolButton>
                </div>
              </template>
            </template>
            <template v-else-if="dialog === 'interval'">
              <label class="field" for="seconds">间隔时间（秒）
                <input id="seconds" v-model.number="seconds" class="value" type="number" min="1" max="86400" step="1" required>
              </label>
              <div class="row">
                <ToolButton v-for="preset in [60,180,300,600]" :key="preset" data-a="preset"
                            class="outline" :data-id="preset" @click="seconds=preset">{{ duration(preset) }}</ToolButton>
              </div>
              <p class="text">定时备份开启后，会在倒计时结束时自动备份。</p>
            </template>
            <label v-else-if="dialog === 'note'" class="field" for="remarks">
              备份备注<textarea id="remarks" v-model="note" rows="4" placeholder="记录当前进度，方便日后查找" class="value"></textarea>
            </label>
            <p v-else-if="dialog === 'remove'" class="wrap">将从游戏库移除「{{ game?.name }}」和它的备份记录。原存档和备份文件都会保留。</p>
            <template v-else-if="record && game">
              <div class="summary">
                <GameImage :file="record.image" class="thumb" />
                <div><p class="wrap">{{ label(record) }}</p><small>{{ day(record) }}　{{ stamp(record) }} · {{ size(record.bytes) }}</small></div>
              </div>
              <template v-if="dialog === 'restore'">
                <p class="text">{{ game.name }} · 恢复到</p>
                <div class="path"><PathText :path="game.save" /></div>
                <p>恢复会覆盖同名文件，其他文件会保留。</p>
                <div class="alert">
                  <Icon name="warning" />
                  <div>{{ game.running ? '游戏正在运行，恢复可能覆盖当前进度。请先退出游戏并备份。' : '请先备份当前进度。' }}使用云存档时，请核对同步方向。</div>
                </div>
              </template>
              <template v-else>
                <p>这条记录和对应的备份目录会一起删除，无法撤销。</p>
                <div class="path"><PathText :path="record.path" /></div>
              </template>
            </template>
          </form>
        </section>
        <footer>
          <ToolButton data-a="dismiss-modal" @click="dismiss">取消</ToolButton>
          <ToolButton type="submit" form="dialog-form" :data-a="dialog === 'restore' ? 'confirm-restore' : 'submit'"
                      :class="destructive ? 'danger' : 'primary'" :icon="dialog === 'restore' ? 'undo' : undefined"
                      :disabled="!!job && (destructive || dialog === 'note')">{{ submitLabel }}</ToolButton>
        </footer>
      </template>
    </template>
  </dialog>
</template>
