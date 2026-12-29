<script setup lang="ts">
import { onMounted, onUnmounted, useTemplateRef } from 'vue'
import { invoke } from '../bridge'
import { execute, game, inLibrary, job, library, maximized, notice, open, replay, tell } from '../archive'
import ThemeButton from './ThemeButton.vue'
import ToolButton from './ToolButton.vue'
import Icon from './Icon.vue'

const slot = useTemplateRef('slot')
const message = useTemplateRef('message')
const observer = new ResizeObserver(([entry]) => {
  const rect = entry.target.getBoundingClientRect()
  const element = message.value!
  element.classList.toggle('in-title', rect.width >= 200)
  element.classList.toggle('compact-title', rect.width >= 200 && rect.width < 316)
  element.style.setProperty('--notice-slot', rect.width + 'px')
  element.style.setProperty('--notice-x', rect.left + rect.width / 2 + 'px')
  element.style.setProperty('--notice-y', rect.top + rect.height / 2 + 'px')
})
onMounted(() => observer.observe(slot.value!))
onUnmounted(() => observer.disconnect())

const windowAction = (action: 'min' | 'max' | 'close' | 'drag') => execute(invoke('window', { action }))
let origin: { x: number; y: number } | undefined
function startDrag(event: PointerEvent) {
  if ((event.target as Element).closest('button')) return
  origin = { x: event.clientX, y: event.clientY }
  ;(event.currentTarget as HTMLElement).setPointerCapture(event.pointerId)
}

function drag(event: PointerEvent) {
  if (!origin || Math.hypot(event.clientX-origin.x, event.clientY-origin.y) < 4) return
  origin = undefined
  ;(event.currentTarget as HTMLElement).releasePointerCapture(event.pointerId)
  windowAction('drag')
}

function focusAction() {
  document.querySelector<HTMLElement>('.dock .save-now,[data-a=add]')?.focus({ preventScroll: true })
}
async function retry() {
  tell()
  await execute(invoke('retry'))
  focusAction()
}
</script>

<template>
  <header class="winbar" data-drag @pointerdown.left="startDrag" @pointermove="drag" @lostpointercapture="origin = undefined"
          @dblclick.left="!($event.target as Element).closest('button') && windowAction('max')">
    <div class="brand">
      <svg aria-hidden="true" class="logo" width="24" height="24" viewBox="0 0 32 32" fill="currentColor">
        <path d="M1 27 13 4h6L7 27zm10 0 10-19 3 6-7 13zm10 0 5-9 5 9z" />
      </svg>
      <div>AutoArchive <span>Next</span></div>
    </div>
    <template v-if="game">
      <span class="divider"></span>
      <ToolButton v-if="inLibrary" icon="left" data-a="replay" class="route" @click="replay()">回放</ToolButton>
      <ToolButton v-else icon="library" data-a="library" class="route" @click="inLibrary = true">游戏库</ToolButton>
    </template>
    <div ref="slot" class="fill"></div>
    <template v-if="library">
      <ThemeButton />
      <ToolButton icon="gear" title="软件设置" data-a="settings" @click="open('settings')" />
    </template>
    <div class="win">
      <button data-win="min" title="最小化" aria-label="最小化" @click="windowAction('min')"></button>
      <button data-win="max" :title="maximized ? '还原' : '最大化'" :aria-label="maximized ? '还原' : '最大化'" @click="windowAction('max')"></button>
      <button data-win="close" title="关闭" aria-label="关闭" @click="windowAction('close')"></button>
    </div>
  </header>
  <div id="message" ref="message" role="status" aria-atomic="true">
    <div v-if="job" class="row">
      <Icon :name="job.kind === '恢复' ? 'restore' : 'backup'" />
      <span>{{ job.kind === '恢复' ? '正在恢复' : '正在备份' }} <b>{{ Math.round(job.progress) }}%</b></span>
      <i class="strip" :style="{transform:'scaleX(' + job.progress / 100 + ')'}"></i>
    </div>
    <div v-else-if="notice" class="row">
      <Icon :name="notice.action ? 'warning' : 'check'" />
      <span v-if="notice.game" class="cut notice-source">{{ notice.game }}</span>
      <template v-if="notice.action">
        <button class="failure-link" :title="notice.text" :aria-label="notice.title + '，' + notice.text"
                @click="open(notice.action === 'settings' ? 'settings' : 'failure')">{{ notice.title }}</button>
        <ToolButton v-if="notice.action === 'retry'" data-a="retry" @click="retry">重试</ToolButton>
        <ToolButton v-if="notice.action === 'settings'" @click="open('settings')">设置</ToolButton>
        <ToolButton icon="x" title="关闭提示" data-a="dismiss" @click="tell();focusAction()" />
      </template>
      <span v-else>{{ notice.text }}</span>
    </div>
  </div>
</template>
