<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, useTemplateRef, watch } from 'vue'
import { invoke, type Game } from '../bridge'
import { execute, job, library, open, records, replay, shelf } from '../archive'
import { label, size, stamp, when } from '../format'
import EmptyBackup from './EmptyBackup.vue'
import GameImage from './GameImage.vue'
import Icon from './Icon.vue'
import RunStatus from './RunStatus.vue'
import SearchField from './SearchField.vue'
import ToolButton from './ToolButton.vue'

const props = defineProps<{ game: Game }>()
const shelves = useTemplateRef('shelves')
const recent = useTemplateRef('recent')
const favorites = useTemplateRef('favorites')
const list = computed(() => {
  const keyword = shelf.query.trim().toLocaleLowerCase()
  return library.value!.games
    .filter(item => (!shelf.favorites || item.favorite) && item.name.toLocaleLowerCase().includes(keyword))
    .sort((a, b) => Number(b.running) - Number(a.running))
})

function focusCurrent() {
  const active = shelves.value?.querySelector<HTMLElement>('[data-current]')
  if (active) {
    active.focus({preventScroll: true})
    active.scrollIntoView({ block: 'nearest' })
  } else document.getElementById('games')?.focus()
}

async function choose(item: Game, enter = true) {
  if (item.id === props.game.id) {
    if (enter) replay()
    else focusCurrent()
    return
  }
  if (await execute(invoke('select', {gameId: item.id}))) await nextTick(focusCurrent)
}

async function star(item: Game) {
  if (await execute(invoke('favorite', {gameId: item.id, favorite: !item.favorite})) && shelf.favorites) {
    favorites.value?.focus({preventScroll:true})
  }
}

function searchEnter(event: KeyboardEvent) {
  if (!event.isComposing && list.value.length) choose(list.value[0], false)
}

function move(event: KeyboardEvent, index: number) {
  if (!event.key.startsWith('Arrow')) return
  event.preventDefault()
  const grid = shelves.value!.querySelector<HTMLElement>('.covers')!
  const columns = getComputedStyle(grid).gridTemplateColumns.split(' ').length
  const delta: Record<string,number> = { ArrowLeft:-1, ArrowRight:1, ArrowUp:-columns, ArrowDown:columns }
  grid.querySelectorAll<HTMLButtonElement>('.jacket')[index + delta[event.key]]?.focus()
}

function reset() {
  shelf.query = ''
  shelf.favorites = false
  document.getElementById('games')?.focus()
}

watch(() => [shelf.query, shelf.favorites], () => { shelves.value!.scrollTop = 0 })
watch(() => props.game.id, () => {
  recent.value!.scrollTop = 0
  shelves.value?.querySelector('[data-current]')?.scrollIntoView({ block:'nearest' })
}, { flush: 'post' })
watch(() => shelf.compact, () => {
  shelves.value?.querySelector('[data-current]')?.scrollIntoView({ block:'nearest' })
}, { flush: 'post' })
onMounted(() => {
  shelves.value!.scrollTop = shelf.scroll
  focusCurrent()
})
onBeforeUnmount(() => { shelf.scroll = shelves.value!.scrollTop })
</script>

<template>
  <div class="library-room fill">
    <section class="shelf col">
      <div class="spread title-line">
        <div class="row"><h1>游戏库</h1><b>{{ library!.games.length }}</b></div>
        <ToolButton icon="plus" class="outline" data-a="add" @click="open('add')">添加游戏</ToolButton>
      </div>
      <div class="spread shelf-tools">
        <div class="row">
          <button data-a="allgames" :aria-pressed="!shelf.favorites" @click="shelf.favorites = false">全部</button>
          <button ref="favorites" data-a="stars" aria-label="收藏" :aria-pressed="shelf.favorites" @click="shelf.favorites = true">
            <Icon name="star" :size="15" /><span>收藏</span>
          </button>
        </div>
        <div class="row">
          <SearchField v-model="shelf.query" id="games" placeholder="搜索游戏" @keydown.enter="searchEnter" />
          <ToolButton :icon="shelf.compact ? 'grid' : 'list'" :title="shelf.compact ? '封面视图' : '列表视图'"
                      data-a="compact" @click="shelf.compact = !shelf.compact" />
        </div>
      </div>
      <div ref="shelves" class="scroll fill" data-scroll="shelf">
        <div v-if="list.length" class="covers" :class="{compact:shelf.compact}">
          <article v-for="(item, index) in list" :key="item.id" class="box-art">
            <button class="jacket" data-a="game" :data-id="item.id" :data-current="item.id === game.id ? '' : undefined"
                    :aria-current="item.id === game.id" :title="item.name + (item.id === game.id ? ' · 进入回放' : '')"
                    :aria-label="item.name + (item.running ? '，运行中' : '，未运行') + (item.id === game.id ? '，已选中，进入回放' : '')"
                    @click="choose(item)" @keydown="move($event,index)">
              <span class="artwork">
                <GameImage v-slot="{ fallback, programIcon }" :file="item.cover" class="portrait" loading="lazy">
                  <span v-if="(fallback || programIcon) && !shelf.compact" class="cover-name"><b>{{ item.name }}</b></span>
                </GameImage>
                <span v-if="item.running" class="playing"><i class="lamp"></i>运行中</span>
              </span>
              <span class="case-title">
                <b class="cut">{{ item.name }}</b>
                <small class="cut">{{ item.running && shelf.compact ? '运行中 · ' : '' }}{{ item.count }} 份备份</small>
              </span>
            </button>
            <ToolButton icon="star" class="favorite" :size="16" :filled="item.favorite" :aria-pressed="item.favorite"
                        :title="(item.favorite ? '取消收藏 · ' : '收藏 · ') + item.name" data-a="star" :data-id="item.id" @click="star(item)" />
          </article>
        </div>
        <div v-else class="blank">
          <Icon :name="shelf.favorites ? 'star' : 'search'" :size="32" />
          <h3>{{ shelf.favorites && !shelf.query ? '还没有收藏的游戏' : '没有找到这款游戏' }}</h3>
          <ToolButton class="outline" data-a="reset-library" @click="reset">显示全部游戏</ToolButton>
        </div>
      </div>
    </section>
    <aside class="case col">
      <div class="summary-block">
        <GameImage :file="game.hero" class="wide" />
        <div class="spread">
          <h2 class="cut" :title="game.name">{{ game.name }}</h2>
          <ToolButton icon="folder" data-a="folders" title="存档目录" @click="open('folders')" />
        </div>
        <div class="spread">
          <RunStatus :running="game.running" />
          <ToolButton icon="film" class="white" data-a="replay" @click="replay()">进入回放</ToolButton>
        </div>
      </div>
      <div class="recent spread">
        <div class="row"><h3>最近备份</h3><small>{{ records.length }} 份</small></div>
        <ToolButton v-if="records.length" icon="right" data-a="history" @click="open('history')">全部记录</ToolButton>
      </div>
      <div ref="recent" class="scroll fill" :class="{timeline:records.length}" data-scroll="recent">
        <div v-for="r in records.slice(0,24)" :key="r.id" class="recent-row">
          <button class="recent-shot fill" data-a="jump" :data-id="r.id" :title="'查看回放 · ' + label(r)" @click="replay(r)">
            <GameImage :file="r.image" class="thumb" loading="lazy" />
            <span class="fill">
              <b class="cut">{{ label(r) }}</b>
              <small class="cut">{{ when(r,true) }} {{ stamp(r) }}{{ r.note ? ' · ' + r.kind : '' }}<span class="recent-size"> · {{ size(r.bytes) }}</span></small>
            </span>
          </button>
          <ToolButton class="outline" data-a="restore" :data-id="r.id" :disabled="!!job" @click="open('restore',r)">恢复</ToolButton>
        </div>
        <ToolButton v-if="records.length > 24" icon="list" class="more outline" data-a="history" @click="open('history')">
          查看全部 {{ records.length }} 份
        </ToolButton>
        <EmptyBackup v-if="!records.length" />
      </div>
    </aside>
  </div>
</template>
