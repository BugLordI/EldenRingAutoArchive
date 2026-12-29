<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue'
import { dialog, game, inLibrary, initialize, initializingError, library, open, replay, subscribe } from './archive'
import Dock from './components/Dock.vue'
import Icon from './components/Icon.vue'
import LibraryView from './components/LibraryView.vue'
import ReplayView from './components/ReplayView.vue'
import Dialogs from './components/Dialogs.vue'
import TitleBar from './components/TitleBar.vue'
import ToolButton from './components/ToolButton.vue'

function focusWorkspace() {
  const action = game.value ? '.dock .save-now' : '.blank button'
  document.querySelector<HTMLElement>(action)?.focus()
}

function shortcuts(event: KeyboardEvent) {
  if (event.isComposing || dialog.value || !game.value) return
  if (event.key === 'Escape' && inLibrary.value) {
    if (event.target instanceof HTMLInputElement && event.target.type === 'search' && event.target.value) return
    replay()
  }
  if (event.ctrlKey && event.key.toLowerCase() === 'f') {
    event.preventDefault()
    const input = document.querySelector<HTMLInputElement>(inLibrary.value ? '#games' : '#lookup')
    if (input?.offsetWidth) {
      input.focus()
      input.select()
    } else open('history')
  }
}

const unsubscribe = subscribe()
onMounted(() => {
  document.addEventListener('keydown', shortcuts)
  initialize()
})
onUnmounted(() => {
  document.removeEventListener('keydown', shortcuts)
  unsubscribe()
})
</script>

<template>
  <a class="skip" href="#workspace" @click.prevent="focusWorkspace">跳到工作区</a>
  <main id="workspace" tabindex="-1" class="theater col">
    <TitleBar />
    <template v-if="game">
      <LibraryView v-if="inLibrary" :game="game" />
      <ReplayView v-else :game="game" />
      <Dock :game="game" />
    </template>
    <div v-else-if="library" class="blank fill">
      <Icon name="game" :size="52" />
      <h2>添加你的第一款游戏</h2>
      <p>选好存档目录，就可以随时备份和恢复进度。</p>
      <ToolButton class="primary" icon="plus" data-a="add" @click="open('add')">添加游戏</ToolButton>
    </div>
    <div v-else-if="initializingError" class="blank fill" role="alert">
      <Icon name="warning" :size="36" />
      <h2>无法读取游戏库</h2>
      <p class="wrap">{{ initializingError }}</p>
      <ToolButton icon="refresh" class="outline" @click="initialize">重试</ToolButton>
    </div>
    <div v-else class="blank fill" role="status">正在读取游戏库…</div>
  </main>
  <Dialogs v-if="library" />
</template>
