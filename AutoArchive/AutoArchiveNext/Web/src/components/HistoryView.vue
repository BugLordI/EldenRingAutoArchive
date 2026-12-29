<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { inLibrary, job, open, query, records, replay } from '../archive'
import type { Backup } from '../bridge'
import { day, label, matches, size, stamp } from '../format'
import SearchField from './SearchField.vue'
import ToolButton from './ToolButton.vue'
import GameImage from './GameImage.vue'

const search = ref(inLibrary.value ? '' : query.value)
const kind = ref('')
const date = ref('')
const limit = ref(40)
const results = computed(() => records.value.filter(r =>
  (!kind.value || r.kind === kind.value) && (!date.value || day(r) === date.value) && matches(r, search.value)
))
watch([search,kind,date], () => { limit.value = 40 })
function show(action: 'detail' | 'restore' | 'note', record: Backup) {
  replay(record)
  open(action, record)
}
function clear() {
  search.value = ''
  kind.value = ''
  date.value = ''
}
</script>

<template>
  <section>
    <div class="tools">
      <SearchField v-model="search" id="history-search" placeholder="备注、日期或时间" />
      <select id="history-kind" v-model="kind" class="value" aria-label="备份方式">
        <option value="">全部方式</option>
        <option>手动</option>
        <option>快捷</option>
        <option>定时</option>
      </select>
      <input id="history-date" v-model="date" type="date" class="value" aria-label="按日期筛选">
      <ToolButton icon="refresh" title="重置筛选" data-a="reset-history" @click="clear" />
    </div>
    <div id="results">
      <div v-for="r in results.slice(0,limit)" :key="r.id" class="history-item">
        <button class="fill" data-a="detail" :data-id="r.id" :title="label(r)" @click="show('detail',r)">
          <GameImage :file="r.image" class="thumb" loading="lazy" />
          <span class="fill">
            <b class="cut">{{ label(r) }}</b>
            <small class="cut">{{ day(r) }}　{{ stamp(r) }}　{{ r.kind }} · {{ size(r.bytes) }}</small>
          </span>
        </button>
        <ToolButton icon="note" title="编辑备注" data-a="edit" @click="show('note',r)" />
        <ToolButton icon="undo" class="outline" data-a="restore" :disabled="!!job" @click="show('restore',r)">恢复</ToolButton>
      </div>
      <ToolButton v-if="results.length > limit" icon="down" class="more outline" data-a="extra" @click="limit+=40">查看更多</ToolButton>
      <div v-else-if="!results.length" class="blank">没有匹配的备份</div>
    </div>
  </section>
</template>
