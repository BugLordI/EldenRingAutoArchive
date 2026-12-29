<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref, useTemplateRef, watch } from 'vue'
import type { Game } from '../bridge'
import { dialog, inLibrary, job, open, query, records, selectedId, setFrame } from '../archive'
import { day, label, matches, size, source, stamp, when } from '../format'
import EmptyBackup from './EmptyBackup.vue'
import GameImage from './GameImage.vue'
import Icon from './Icon.vue'
import RunStatus from './RunStatus.vue'
import SearchField from './SearchField.vue'
import ToolButton from './ToolButton.vue'

defineProps<{ game: Game }>()
const reel = useTemplateRef('reel')
const side = useTemplateRef('side')
const limit = ref(40)
const list = computed(() => records.value.filter(r => matches(r, query.value)))
const index = computed(() => Math.max(0, list.value.findIndex(r => r.id === selectedId.value)))
const current = computed(() => list.value[index.value])
const visible = computed(() => list.value.slice(0, limit.value))

function follow() {
  reel.value?.querySelector('[aria-current=true]')?.scrollIntoView({block:'nearest', inline:'nearest'})
  side.value?.querySelector('[aria-current=true]')?.scrollIntoView({block:'nearest'})
}

watch(query, () => { limit.value = Math.ceil((index.value+1)/40) * 40 })
watch(index, position => {
  if (position >= limit.value) limit.value = Math.ceil((position+1)/40) * 40
}, { immediate:true })
watch(() => current.value?.id, follow, { flush:'post' })

async function clearQuery() {
  if (current.value) setFrame(current.value)
  query.value = ''
  await nextTick()
  follow()
  document.querySelector<HTMLElement>('.frame[aria-current=true],.stage .blank .save-now')?.focus({ preventScroll:true })
}

function step(delta: number, vertical = false) {
  const item = list.value[index.value + delta]
  if (!item) return
  setFrame(item)
  nextTick(() => {
    const container = vertical ? side.value : reel.value
    container?.querySelector<HTMLElement>('[aria-current=true]')?.focus({ preventScroll: true })
  })
}

function onKey(event: KeyboardEvent) {
  if (dialog.value || (event.target as Element).matches('input,textarea,select')) return
  const vertical = (event.target as Element).matches('.cut-row')
  if (['ArrowLeft','ArrowRight'].includes(event.key) || (vertical && ['ArrowUp','ArrowDown'].includes(event.key))) {
    event.preventDefault()
    step(['ArrowLeft','ArrowUp'].includes(event.key) ? -1 : 1, vertical)
  }
}

function wheel(event: WheelEvent) {
  if (reel.value && Math.abs(event.deltaY) > Math.abs(event.deltaX)) {
    event.preventDefault()
    reel.value.scrollLeft += event.deltaY
  }
}

onMounted(() => {
  document.addEventListener('keydown', onKey)
  follow()
})
onUnmounted(() => document.removeEventListener('keydown', onKey))
</script>

<template>
  <div class="room fill">
    <div class="col fill">
      <section class="stage fill" :class="{ 'no-records':!current }">
        <GameImage v-slot="{ fallback }" class="scene-main" :file="current ? current.image : game.hero" :alt="current ? '备份时的游戏画面' : ''">
          <div class="overlay">
            <div class="venue">
              <button data-a="library" :title="game.name + ' · 切换游戏'" :aria-label="'打开游戏库，当前为' + game.name" @click="inLibrary = true">
                <h1 class="cut">{{ game.name }}</h1><Icon name="down" />
              </button>
              <RunStatus :running="game.running" />
              <span v-if="current && fallback" class="no-capture"><Icon name="image" :size="15" />无截图</span>
              <ToolButton icon="folder" title="存档目录" data-a="folders" @click="open('folders')" />
            </div>
            <div class="fill"></div>
            <template v-if="current">
              <div class="spread frame-label">
                <div class="col fill">
                  <h2 class="wrap" :title="label(current)">{{ label(current) }}</h2>
                  <div class="row picture-caption">
                    <time :datetime="current.time">{{ fallback ? day(current) : when(current) }}　{{ stamp(current) }}</time>
                    <template v-if="current.note"><i></i><span>{{ current.kind }}备份</span></template>
                    <i></i>{{ size(current.bytes) }}<span v-if="current.id === game.current" class="restored">已恢复</span>
                  </div>
                </div>
                <div class="row actions">
                  <ToolButton icon="note" title="编辑备注" data-a="edit" @click="open('note',current)" />
                  <ToolButton icon="more" title="备份详情" data-a="detail" @click="open('detail',current)" />
                  <ToolButton icon="undo" class="white" data-a="restore" :data-id="current.id" :disabled="!!job" @click="open('restore',current)">
                    恢复此存档
                  </ToolButton>
                </div>
              </div>
            </template>
            <EmptyBackup v-else :filtered="!!query" @clear="clearQuery" />
          </div>
        </GameImage>
      </section>
      <div v-if="current" class="film-board">
        <div class="spread reel-head">
          <div class="row">
            <h2>备份回放</h2><small>{{ index+1 }} / {{ list.length }}</small>
            <ToolButton v-if="query" icon="x" :size="14" data-a="clear" class="clear-query"
                        :title="'清除筛选 · ' + query" :aria-label="'清除筛选，当前条件为' + query" @click="clearQuery">
              清除筛选<span class="cut">{{ query }}</span>
            </ToolButton>
          </div>
          <div class="row">
            <ToolButton icon="list" class="all" data-a="history" @click="open('history')">全部记录</ToolButton>
            <ToolButton icon="left" title="更新一份（←）" data-a="step" data-id="-1" :disabled="!index" @click="step(-1)" />
            <ToolButton icon="right" title="更早一份（→）" data-a="step" data-id="1" :disabled="index === list.length-1" @click="step(1)" />
          </div>
        </div>
        <div ref="reel" class="reel" data-scroll="film" role="group" aria-label="回放胶片，按左右方向键切换" @wheel="wheel">
          <button v-for="(r, i) in visible" :key="r.id" class="frame" :data-id="r.id" data-a="frame"
                  :tabindex="current.id === r.id ? 0 : -1" :aria-current="current.id === r.id"
                  :aria-label="label(r) + ' · ' + day(r) + ' ' + stamp(r)" :title="label(r) + ' · ' + when(r) + ' ' + stamp(r)"
                  @click="setFrame(r)">
            <span class="frame-photo">
              <GameImage v-slot="{ fallback }" :file="r.image" class="frame-img" loading="lazy">
                <span v-if="fallback" class="frame-note cut">{{ label(r) }}</span>
              </GameImage>
              <span v-if="!i || day(r) !== day(visible[i-1])" class="film-date">{{ when(r) }}</span>
            </span>
            <span class="frame-time"><Icon :name="source[r.kind]" :size="13" />{{ stamp(r) }}</span>
          </button>
          <ToolButton v-if="list.length > limit" class="outline more" data-a="more" icon="down" tabindex="-1" @click="limit+=40">
            查看更多（剩余 {{ list.length-limit }} 条）
          </ToolButton>
        </div>
      </div>
    </div>
    <aside class="cutlist col">
      <div class="spread">
        <h2>备份列表</h2>
        <ToolButton icon="filter" title="筛选记录" data-a="history" @click="open('history')" />
      </div>
      <SearchField v-model="query" id="lookup" placeholder="查找备注或日期" />
      <div ref="side" class="scroll fill" data-scroll="side" role="group" aria-label="备份列表，按上下方向键切换">
        <button v-for="r in visible" :key="r.id" class="cut-row" :tabindex="current.id === r.id ? 0 : -1"
                :aria-current="current.id === r.id" data-a="frame" :data-id="r.id" @click="setFrame(r)">
          <GameImage :file="r.image" class="thumb" loading="lazy" />
          <span class="fill"><b class="cut">{{ label(r) }}</b><small class="cut">{{ when(r) }}　{{ stamp(r) }}</small></span>
        </button>
        <ToolButton v-if="list.length > limit" class="outline more" data-a="more" icon="down" tabindex="-1" @click="limit+=40">
          查看更多（剩余 {{ list.length-limit }} 条）
        </ToolButton>
      </div>
    </aside>
  </div>
</template>
