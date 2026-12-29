<script setup lang="ts">
import { invoke, type Game } from '../bridge'
import { countdown, duration } from '../format'
import { draft, execute, inLibrary, job, library, open, remaining, saveBackup, settings } from '../archive'
import Icon from './Icon.vue'
import ToolButton from './ToolButton.vue'

const props = defineProps<{ game: Game }>()
function toggle() {
  const { id: gameId, auto, interval } = props.game
  execute(invoke('schedule', {gameId, auto: !auto, interval}))
}

function submit(event: KeyboardEvent) {
  if (!event.isComposing && !job.value) saveBackup()
}
</script>

<template>
  <footer class="dock spread">
    <div class="row sync">
      <button class="toggle" role="switch" aria-label="定时备份" :aria-checked="game.auto" data-a="auto" @click="toggle">
        定时备份<i></i>
      </button>
      <ToolButton class="time-btn" data-a="interval" title="调整备份间隔" @click="open('interval')">
        {{ duration(game.interval) }}<Icon name="down" :size="14" />
      </ToolButton>
      <span class="divider"></span>
      <span class="muted">下次备份</span>
      <span data-clock>{{ game.auto ? countdown(remaining) : '已关闭' }}</span>
    </div>
    <div class="row snap">
      <span v-if="inLibrary" class="row backup-target" :title="'当前备份目标 · ' + game.name">
        <Icon name="game" :size="17" /><b class="cut">{{ game.name }}</b>
      </span>
      <label>
        <Icon name="edit" :size="16" />
        <input id="draft" v-model="draft" data-note aria-label="备份备注" autocomplete="off"
               placeholder="为这次备份添加备注" :disabled="job?.kind === '手动'" @keydown.enter="submit">
      </label>
      <ToolButton icon="note" data-a="note" title="备份并添加备注" :disabled="!!job" @click="open('note')" />
      <ToolButton icon="save" data-a="backup" :title="'立即备份 · ' + game.name"
                  class="primary save-now" :disabled="!!job" @click="saveBackup()">
        立即备份<kbd v-if="!library?.hotkeyError" :class="{ combination: settings.key.length > 3 }">{{ settings.key }}</kbd>
      </ToolButton>
    </div>
  </footer>
</template>
