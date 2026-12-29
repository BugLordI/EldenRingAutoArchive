<script setup lang="ts">
import { job, saveBackup } from '../archive'
import Icon from './Icon.vue'
import ToolButton from './ToolButton.vue'
defineProps<{ filtered?: boolean }>()
defineEmits<{ clear: [] }>()
</script>

<template>
  <div v-if="filtered" class="blank">
    <Icon name="search" :size="32" />
    <h3>没有匹配的备份</h3>
    <p>换一个日期或关键词试试。</p>
    <ToolButton class="outline" data-a="clear" @click="$emit('clear')">清除筛选</ToolButton>
  </div>
  <div v-else class="blank">
    <Icon name="archive" :size="32" />
    <h3>还没有备份</h3>
    <p>创建第一份备份，留住当前进度。</p>
    <ToolButton icon="backup" class="primary save-now" data-a="backup" :disabled="!!job" @click="saveBackup()">创建备份</ToolButton>
  </div>
</template>
