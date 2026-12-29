<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { imageUrl } from '../bridge'
import illustration from '../assets/fallback-wide.jpg'

defineOptions({inheritAttrs: false})
const props = defineProps<{ file: string; alt?: string }>()
const failed = ref(false)
const fallback = computed(() => !props.file || failed.value)
const source = computed(() => fallback.value ? illustration : imageUrl(props.file))
watch(() => props.file, () => { failed.value = false })
</script>

<template>
  <img v-bind="$attrs" :key="source" :class="{ 'default-image': fallback }"
       :src="source" :alt="fallback ? '' : (alt ?? '')" draggable="false" @error="failed = true">
  <slot :fallback="fallback" />
</template>
