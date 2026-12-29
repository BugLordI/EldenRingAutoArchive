<script setup lang="ts">
import { computed } from 'vue'

const props = defineProps<{ path: string }>()
const segments = computed(() => props.path.split('\\'))
</script>

<template>
  <template v-for="(part, i) in segments" :key="i">
    <wbr v-if="i">
    <span class="path-part">{{ part }}{{ i < segments.length - 1 ? '\\' : '' }}</span>
  </template>
</template>
